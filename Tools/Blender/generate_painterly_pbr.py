import os
import bpy
import numpy as np

TEX_DIR = r"e:\01_Downloads\Downloads\Thử làm game bằng AI\TangleUntangler\Assets\Art\Textures"


def load_rgba(path):
    img = bpy.data.images.load(path, check_existing=False)
    w, h = img.size
    arr = np.array(img.pixels[:], dtype=np.float32).reshape((h, w, 4))
    bpy.data.images.remove(img)
    return arr


def save_rgba(path, arr):
    h, w, _ = arr.shape
    arr = np.clip(arr, 0.0, 1.0).astype(np.float32)
    img = bpy.data.images.new(os.path.basename(path), width=w, height=h, alpha=True)
    img.pixels[:] = arr.ravel()
    img.filepath_raw = path
    img.file_format = 'PNG'
    img.save()
    bpy.data.images.remove(img)


def box_mean_var(img, r):
    """Fast integral-image box mean and variance for RGB (H, W, 3)."""
    h, w, c = img.shape
    pad = np.pad(img, ((r, r), (r, r), (0, 0)), mode='wrap')
    ph, pw, _ = pad.shape
    s1 = np.zeros((ph + 1, pw + 1, c), dtype=np.float32)
    s2 = np.zeros((ph + 1, pw + 1, c), dtype=np.float32)
    s1[1:, 1:] = np.cumsum(np.cumsum(pad, axis=0), axis=1)
    s2[1:, 1:] = np.cumsum(np.cumsum(pad * pad, axis=0), axis=1)

    def rect_sum(sat, y0, x0, bh, bw):
        y1 = y0 + bh
        x1 = x0 + bw
        return sat[y1:y1 + h, x1:x1 + w] - sat[y0:y0 + h, x1:x1 + w] - sat[y1:y1 + h, x0:x0 + w] + sat[y0:y0 + h, x0:x0 + w]

    area = float((r + 1) * (r + 1))
    means = []
    vars_ = []
    for dy, dx in ((0, 0), (0, r), (r, 0), (r, r)):
        m = rect_sum(s1, dy, dx, r + 1, r + 1) / area
        m2 = rect_sum(s2, dy, dx, r + 1, r + 1) / area
        v = np.maximum(0.0, (m2 - m * m).mean(axis=2))
        means.append(m)
        vars_.append(v)
    return means, vars_


def kuwahara_painterly(rgb, radius=3, strength=0.72):
    """Oil-paint Kuwahara filter that turns noisy photo detail into crisp Dishonored/Arcane brush strokes."""
    means, vars_ = box_mean_var(rgb, radius)
    var_stack = np.stack(vars_, axis=0)  # (4, H, W)
    best = np.argmin(var_stack, axis=0)  # (H, W)
    mean_stack = np.stack(means, axis=0) # (4, H, W, 3)
    h, w = best.shape
    ys, xs = np.meshgrid(np.arange(h), np.arange(w), indexing='ij')
    painted = mean_stack[best, ys, xs]
    return rgb * (1.0 - strength) + painted * strength


def add_painterly_grade(path, tint_rgb, contrast=1.18, sat=0.88, radius=3, strength=0.72, damp_streaks=False, rust_blotches=False):
    if not os.path.exists(path):
        print(f"[SKIP] Missing {path}")
        return
    rgba = load_rgba(path)
    rgb = rgba[:, :, :3]
    rgb = kuwahara_painterly(rgb, radius=radius, strength=strength)

    # Contrast around 0.45 pivot + saturation + stylized tint
    luma = rgb[:, :, 0:1] * 0.299 + rgb[:, :, 1:2] * 0.587 + rgb[:, :, 2:3] * 0.114
    rgb = luma + (rgb - luma) * sat
    rgb = (rgb - 0.45) * contrast + 0.45
    rgb = rgb * np.array(tint_rgb, dtype=np.float32)[None, None, :]

    h, w, _ = rgb.shape
    y = np.linspace(0.0, 1.0, h, dtype=np.float32)[:, None]
    x = np.linspace(0.0, 1.0, w, dtype=np.float32)[None, :]

    if damp_streaks:
        # Subtle vertical moisture grime streaks matching the teal-slate concrete walls in reference
        streak = 0.5 + 0.5 * np.sin(x * 37.0 + np.sin(y * 7.0) * 1.4) * np.cos(x * 19.0)
        damp_mask = np.clip((1.0 - y * 0.75) * streak, 0.0, 1.0)[:, :, None]
        rgb = rgb * (1.0 - damp_mask * 0.22) + np.array([0.08, 0.14, 0.16], dtype=np.float32) * (damp_mask * 0.18)

    if rust_blotches:
        # Painterly burnt-orange rust pockets on dark cast iron (like the vise & breaker box in reference)
        blob = (
            np.sin(x * 18.0 + y * 9.0) * np.cos(y * 23.0 - x * 11.0)
            + 0.5 * np.sin(x * 43.0 - y * 31.0)
        )
        rust = np.clip((blob - 0.35) * 1.6, 0.0, 1.0)[:, :, None]
        rust_col = np.array([0.42, 0.18, 0.09], dtype=np.float32)[None, None, :]
        rgb = rgb * (1.0 - rust * 0.65) + rust_col * (rust * 0.65)

    out = np.concatenate([np.clip(rgb, 0.0, 1.0), rgba[:, :, 3:4]], axis=2)
    save_rgba(path, out)
    print(f"[PAINTERLY] Styled {os.path.basename(path)}")


def generate_kiln_brick_pbr():
    """Generates a 1024x1024 stylized painterly brick kiln PBR suite (Base, Normal, Mask/AO)."""
    w, h = 1024, 1024
    rng = np.random.default_rng(707)
    rows, cols = 16, 8
    bh = h // rows
    bw = w // cols

    base = np.zeros((h, w, 3), dtype=np.float32)
    height = np.zeros((h, w), dtype=np.float32)
    ao = np.ones((h, w), dtype=np.float32)
    smooth = np.full((h, w), 0.16, dtype=np.float32)

    # Dark mortar background
    mortar_col = np.array([0.16, 0.17, 0.16], dtype=np.float32)
    base[:, :] = mortar_col
    height[:, :] = 0.18
    ao[:, :] = 0.38

    yy, xx = np.meshgrid(np.arange(h), np.arange(w), indexing='ij')
    noise = (
        0.5 * np.sin(xx * 0.05 + yy * 0.03) * np.cos(yy * 0.07 - xx * 0.02)
        + 0.3 * np.sin(xx * 0.19 - yy * 0.13)
        + 0.2 * rng.normal(0.0, 0.35, (h, w)).astype(np.float32)
    )

    for r in range(rows):
        y0 = r * bh
        y1 = min(h, y0 + bh)
        offset = (bw // 2) if (r % 2 == 1) else 0
        for c in range(-1, cols + 1):
            x0 = c * bw + offset
            x1 = x0 + bw
            pad_y = 5
            pad_x = 6
            iy0 = max(0, y0 + pad_y)
            iy1 = min(h, y1 - pad_y)
            ix0 = max(0, x0 + pad_x)
            ix1 = min(w, x1 - pad_x)
            if iy1 <= iy0 or ix1 <= ix0:
                continue

            # Warm dusty terracotta / smoked clay brick color variation
            tone = rng.uniform(0.80, 1.18)
            soot = rng.uniform(0.0, 0.24)
            bcol = np.array([0.46, 0.26, 0.20], dtype=np.float32) * tone
            bcol = bcol * (1.0 - soot) + np.array([0.14, 0.13, 0.12], dtype=np.float32) * soot

            # Beveled height + subtle dark ink AO near mortar edges
            by = np.linspace(0.0, 1.0, iy1 - iy0, dtype=np.float32)[:, None]
            bx = np.linspace(0.0, 1.0, ix1 - ix0, dtype=np.float32)[None, :]
            edge = np.minimum(np.minimum(by, 1.0 - by) * 6.0, np.minimum(bx, 1.0 - bx) * 8.0)
            bevel = np.clip(edge, 0.0, 1.0)

            n_patch = noise[iy0:iy1, ix0:ix1]
            brick_rgb = bcol[None, None, :] * (0.90 + 0.20 * n_patch[:, :, None])
            # Darken edges like painterly ink crevices
            brick_rgb *= (0.72 + 0.28 * bevel[:, :, None])

            base[iy0:iy1, ix0:ix1] = brick_rgb
            height[iy0:iy1, ix0:ix1] = 0.35 + 0.55 * bevel + 0.08 * n_patch
            ao[iy0:iy1, ix0:ix1] = 0.50 + 0.50 * bevel
            smooth[iy0:iy1, ix0:ix1] = 0.14 + 0.08 * bevel

    # Top-to-bottom soot & kiln heat grime gradient
    grad_y = np.linspace(0.0, 1.0, h, dtype=np.float32)[:, None, None]
    soot_top = np.clip((grad_y - 0.55) * 1.4, 0.0, 0.45)
    base = base * (1.0 - soot_top) + np.array([0.10, 0.11, 0.11], dtype=np.float32) * soot_top
    base = kuwahara_painterly(base, radius=3, strength=0.68)

    # Normal map from height field
    gx = (np.roll(height, -1, axis=1) - np.roll(height, 1, axis=1)) * 3.8
    gy = (np.roll(height, -1, axis=0) - np.roll(height, 1, axis=0)) * 3.8
    nz = np.ones_like(height)
    inv = 1.0 / np.sqrt(gx * gx + gy * gy + nz * nz)
    nrm = np.stack([(-gx * inv) * 0.5 + 0.5, (-gy * inv) * 0.5 + 0.5, (nz * inv) * 0.5 + 0.5, np.ones_like(height)], axis=2)

    # URP Mask (R=Metallic 0, G=AO, B=0, A=Smoothness)
    mask = np.stack([np.zeros_like(ao), ao, np.zeros_like(ao), smooth], axis=2)
    base_rgba = np.concatenate([base, np.ones((h, w, 1), dtype=np.float32)], axis=2)

    save_rgba(os.path.join(TEX_DIR, "T_KilnBrick_Base.png"), base_rgba)
    save_rgba(os.path.join(TEX_DIR, "T_KilnBrick_Normal.png"), nrm)
    save_rgba(os.path.join(TEX_DIR, "T_KilnBrick_Mask.png"), mask)
    print("[PAINTERLY] Generated T_KilnBrick_{Base,Normal,Mask}.png")


def main():
    add_painterly_grade(os.path.join(TEX_DIR, "T_ConcreteWall_Base.png"), (0.74, 0.90, 0.94), contrast=1.24, sat=0.82, radius=3, strength=0.72, damp_streaks=True)
    add_painterly_grade(os.path.join(TEX_DIR, "T_ConcreteFloor_Base.png"), (0.72, 0.80, 0.84), contrast=1.22, sat=0.78, radius=3, strength=0.68, damp_streaks=True)
    add_painterly_grade(os.path.join(TEX_DIR, "T_BenchWood_Base.png"), (1.02, 0.88, 0.72), contrast=1.20, sat=0.92, radius=3, strength=0.65)
    add_painterly_grade(os.path.join(TEX_DIR, "T_CedarWood_Base.png"), (1.06, 0.90, 0.70), contrast=1.18, sat=0.96, radius=2, strength=0.58)
    add_painterly_grade(os.path.join(TEX_DIR, "T_BrushedSteel_Base.png"), (0.82, 0.88, 0.92), contrast=1.22, sat=0.72, radius=2, strength=0.60, rust_blotches=True)
    add_painterly_grade(os.path.join(TEX_DIR, "T_RustyIron_Base.png"), (0.86, 0.76, 0.70), contrast=1.28, sat=0.92, radius=3, strength=0.72, rust_blotches=True)
    generate_kiln_brick_pbr()
    print("[PAINTERLY] All stylized PBR textures updated cleanly.")


if __name__ == "__main__":
    main()

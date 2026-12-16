import * as pc from 'playcanvas';

const containerCache = new Map();
const textureCache = new Map();

/**
 * Loads and caches a GLB container asset from URL.
 * @param {pc.AppBase} app
 * @param {string} url
 * @returns {Promise<pc.Asset>}
 */
export function loadGlbAsset(app, url) {
    if (containerCache.has(url)) {
        return containerCache.get(url);
    }

    const promise = new Promise((resolve, reject) => {
        app.assets.loadFromUrl(url, 'container', (err, asset) => {
            if (err || !asset) {
                containerCache.delete(url);
                reject(err || new Error(`Failed to load GLB: ${url}`));
                return;
            }
            resolve(asset);
        });
    });

    containerCache.set(url, promise);
    return promise;
}

/**
 * Loads and caches a Texture2D asset from URL.
 * @param {pc.AppBase} app
 * @param {string} url
 * @returns {Promise<pc.Texture|null>}
 */
export function loadTexture(app, url) {
    if (textureCache.has(url)) {
        return textureCache.get(url);
    }

    const promise = new Promise((resolve) => {
        app.assets.loadFromUrl(url, 'texture', (err, asset) => {
            if (err || !asset?.resource) {
                resolve(null);
                return;
            }
            const tex = asset.resource;
            tex.addressU = pc.ADDRESS_REPEAT;
            tex.addressV = pc.ADDRESS_REPEAT;
            resolve(tex);
        });
    });

    textureCache.set(url, promise);
    return promise;
}

/**
 * Computes combined world-space AABB across all RenderComponent mesh instances under an entity.
 * @param {pc.Entity} entity
 * @returns {pc.BoundingBox|null}
 */
export function computeEntityWorldBounds(entity) {
    const renders = entity.findComponents('render');
    let combined = null;
    for (const render of renders) {
        if (!render.enabled) continue;
        for (const mi of render.meshInstances) {
            if (!combined) {
                combined = mi.aabb.clone();
            } else {
                combined.add(mi.aabb);
            }
        }
    }
    return combined;
}

/**
 * Instantiates a GLB into an entity wrapper whose origin sits at bottom-center (0, 0, 0),
 * scaled uniformly so its longest edge (or height) matches targetSize meters.
 * Keeping an inner VisualRoot handles arbitrary native GLB pivots cleanly.
 *
 * @param {pc.AppBase} app
 * @param {object} opts
 * @returns {Promise<pc.Entity>}
 */
export async function instantiateFittedModel(app, opts) {
    const {
        url,
        name = 'Model',
        targetSize = 0.8,
        heightOnly = false,
        exactSize = null,
        position = [0, 0, 0],
        rotation = [0, 0, 0],
        scale = null,
        materialOverride = null,
        metadata = {}
    } = opts;

    const asset = await loadGlbAsset(app, url);
    const holder = new pc.Entity(name);
    const visual = asset.resource.instantiateRenderEntity({
        castShadows: true,
        receiveShadows: true
    });
    visual.name = `${name}_Visual`;
    holder.addChild(visual);

    // Temporarily add to root to calculate world-accurate AABB at identity rotation/scale
    app.root.addChild(holder);

    if (materialOverride) {
        for (const render of visual.findComponents('render')) {
            for (const mi of render.meshInstances) {
                mi.material = materialOverride;
            }
        }
    }

    const rawBox = computeEntityWorldBounds(visual);
    if (rawBox) {
        const sizeX = Math.max(0.001, rawBox.halfExtents.x * 2);
        const sizeY = Math.max(0.001, rawBox.halfExtents.y * 2);
        const sizeZ = Math.max(0.001, rawBox.halfExtents.z * 2);

        if (exactSize) {
            visual.setLocalScale(
                exactSize[0] / sizeX,
                exactSize[1] / sizeY,
                exactSize[2] / sizeZ
            );
        } else if (targetSize > 0) {
            const current = heightOnly ? sizeY : Math.max(sizeX, sizeY, sizeZ);
            const factor = targetSize / current;
            visual.setLocalScale(factor, factor, factor);
        }

        // Recompute bounds after scaling and shift visual so bottom-center rests at holder (0, 0, 0)
        const scaledBox = computeEntityWorldBounds(visual);
        if (scaledBox) {
            const minY = scaledBox.center.y - scaledBox.halfExtents.y;
            visual.setLocalPosition(-scaledBox.center.x, -minY, -scaledBox.center.z);
        }
    }

    holder.setPosition(position[0], position[1], position[2]);
    holder.setEulerAngles(rotation[0], rotation[1], rotation[2]);
    if (scale) {
        holder.setLocalScale(scale[0], scale[1], scale[2]);
    }

    // Play first skeletal animation gently if present (e.g., SM_Basement_Son)
    if (asset.resource.animations?.length > 0 && !visual.anim) {
        try {
            const animComp = visual.addComponent('anim', { activate: true });
            const firstClip = asset.resource.animations[0];
            if (firstClip?.resource) {
                animComp.assignAnimation('Idle', firstClip.resource, undefined, 1.0, true);
            }
        } catch {
            // Static model or missing rig root; safe to ignore
        }
    }

    holder.__meta = {
        ...metadata,
        isEditableProp: true,
        url
    };

    return holder;
}

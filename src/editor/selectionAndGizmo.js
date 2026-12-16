import * as pc from 'playcanvas';
import { computeEntityWorldBounds } from '../utils/glbLoader.js';

function snapshotTransform(entity) {
    return {
        pos: entity.getPosition().clone(),
        rot: entity.getEulerAngles().clone(),
        scl: entity.getLocalScale().clone()
    };
}

function applyTransform(entity, snap) {
    entity.setPosition(snap.pos);
    entity.setEulerAngles(snap.rot);
    entity.setLocalScale(snap.scl);
}

/**
 * Manages object picking (PlayCanvas Picker + surface depth), TransformGizmos,
 * wireframe bounding box selection highlight, and pointer coordination with CameraControls.
 */
export class SceneEditorController {
    constructor({ app, canvas, cameraEntity, cameraControls, history, onSelectionChange, onTransformChange, ignoreEntities = [] }) {
        this.app = app;
        this.canvas = canvas;
        this.cameraEntity = cameraEntity;
        this.cameraControls = cameraControls;
        this.history = history;
        this.onSelectionChange = onSelectionChange;
        this.onTransformChange = onTransformChange;
        this.ignoreEntities = ignoreEntities;

        this.selectedEntity = null;
        this.allowPickArchitecture = false;
        this.activeGizmoName = 'translate';
        this.coordSpace = 'world';
        this.snapEnabled = false;
        this.snapStep = 0.1;

        this._gizmoInteracting = false;
        this._dragStartSnap = null;
        this._pointerDownXY = null;
        this._wireVecs = Array.from({ length: 24 }, () => new pc.Vec3());

        const gizmoLayer = pc.Gizmo.createLayer(app);
        this.gizmoLayer = gizmoLayer;

        const camComp = cameraEntity.camera;
        this.translateGizmo = new pc.TranslateGizmo(camComp, gizmoLayer);
        this.rotateGizmo = new pc.RotateGizmo(camComp, gizmoLayer);
        this.scaleGizmo = new pc.ScaleGizmo(camComp, gizmoLayer);

        this.gizmos = {
            translate: this.translateGizmo,
            rotate: this.rotateGizmo,
            scale: this.scaleGizmo
        };

        for (const gizmo of Object.values(this.gizmos)) {
            gizmo.size = 1.05;
            gizmo.readout = true;
            gizmo.snapIncrement = this.snapStep;
            gizmo.snapAngleIncrement = 15;

            gizmo.on('pointer:down', (_x, _y, meshInstance) => {
                if (meshInstance) {
                    this._gizmoInteracting = true;
                    if (this.cameraControls) {
                        this.cameraControls.enabled = false;
                    }
                }
            });

            gizmo.on('transform:start', () => {
                this._gizmoInteracting = true;
                if (this.cameraControls) {
                    this.cameraControls.enabled = false;
                }
                if (this.selectedEntity) {
                    this._dragStartSnap = snapshotTransform(this.selectedEntity);
                }
            });

            gizmo.on('transform:move', () => {
                if (this.selectedEntity) {
                    this.onTransformChange?.(this.selectedEntity, false);
                }
            });

            gizmo.on('transform:end', () => {
                this._gizmoInteracting = false;
                if (this.cameraControls) {
                    this.cameraControls.enabled = true;
                }
                if (this.selectedEntity && this._dragStartSnap) {
                    const before = this._dragStartSnap;
                    const after = snapshotTransform(this.selectedEntity);
                    const target = this.selectedEntity;
                    this.history.push({
                        undo: () => {
                            applyTransform(target, before);
                            this.reattachGizmo();
                            this.onTransformChange?.(target, true);
                        },
                        redo: () => {
                            applyTransform(target, after);
                            this.reattachGizmo();
                            this.onTransformChange?.(target, true);
                        }
                    });
                    this._dragStartSnap = null;
                    this.onTransformChange?.(this.selectedEntity, true);
                }
            });
        }

        const w = Math.max(1, canvas.clientWidth || window.innerWidth);
        const h = Math.max(1, canvas.clientHeight || window.innerHeight);
        this.picker = new pc.Picker(app, w, h, true);

        this._bindCanvasEvents();
        this._bindRenderHighlight();
    }

    get activeGizmo() {
        return this.gizmos[this.activeGizmoName];
    }

    _bindCanvasEvents() {
        this.canvas.addEventListener('pointerdown', (e) => {
            if (e.button === 0 && !this._gizmoInteracting) {
                this._pointerDownXY = { x: e.offsetX, y: e.offsetY };
            }
        });

        window.addEventListener('pointerup', (e) => {
            if (this._gizmoInteracting) {
                this._gizmoInteracting = false;
                if (this.cameraControls) {
                    this.cameraControls.enabled = true;
                }
            }

            if (e.button === 0 && this._pointerDownXY && e.target === this.canvas) {
                const dx = e.offsetX - this._pointerDownXY.x;
                const dy = e.offsetY - this._pointerDownXY.y;
                if (Math.hypot(dx, dy) < 5) {
                    this.pickAtScreen(e.offsetX, e.offsetY);
                }
            }
            this._pointerDownXY = null;
        });

        window.addEventListener('resize', () => {
            const w = Math.max(1, this.canvas.clientWidth);
            const h = Math.max(1, this.canvas.clientHeight);
            this.picker.resize(w, h);
        });
    }

    _bindRenderHighlight() {
        const highlightColor = new pc.Color(0.95, 0.72, 0.28, 1);
        this.app.on('update', () => {
            if (!this.selectedEntity || !this.selectedEntity.enabled) return;
            const box = computeEntityWorldBounds(this.selectedEntity);
            if (!box) return;

            const c = box.center;
            const he = box.halfExtents;
            const minX = c.x - he.x, maxX = c.x + he.x;
            const minY = c.y - he.y, maxY = c.y + he.y;
            const minZ = c.z - he.z, maxZ = c.z + he.z;

            const corners = [
                [minX, minY, minZ], [maxX, minY, minZ],
                [maxX, minY, maxZ], [minX, minY, maxZ],
                [minX, maxY, minZ], [maxX, maxY, minZ],
                [maxX, maxY, maxZ], [minX, maxY, maxZ]
            ];
            const edges = [
                [0, 1], [1, 2], [2, 3], [3, 0],
                [4, 5], [5, 6], [6, 7], [7, 4],
                [0, 4], [1, 5], [2, 6], [3, 7]
            ];

            for (let i = 0; i < edges.length; i++) {
                const [a, b] = edges[i];
                const ca = corners[a];
                const cb = corners[b];
                this._wireVecs[i * 2].set(ca[0], ca[1], ca[2]);
                this._wireVecs[i * 2 + 1].set(cb[0], cb[1], cb[2]);
            }
            this.app.drawLines(this._wireVecs, highlightColor);
        });
    }

    _findEditableRoot(node) {
        let cur = node;
        while (cur && cur !== this.app.root) {
            if (cur.__meta?.isEditableProp) {
                return cur;
            }
            if (cur.__meta?.isArchitecture && this.allowPickArchitecture && !cur.__meta?.isCeiling) {
                return cur;
            }
            cur = cur.parent;
        }
        return null;
    }

    _ensurePickerSized() {
        const w = Math.max(1, this.canvas.clientWidth);
        const h = Math.max(1, this.canvas.clientHeight);
        if (this.picker.width !== w || this.picker.height !== h) {
            this.picker.resize(w, h);
        }
    }

    _preparePickerBuffer() {
        this._ensurePickerSized();
        const worldLayer = this.app.scene.layers.getLayerByName('World');
        const hidden = [];
        for (const ent of this.ignoreEntities) {
            if (ent?.enabled) {
                ent.enabled = false;
                hidden.push(ent);
            }
        }
        try {
            this.picker.prepare(this.cameraEntity.camera, this.app.scene, worldLayer ? [worldLayer] : undefined);
        } finally {
            for (const ent of hidden) {
                ent.enabled = true;
            }
        }
    }

    async pickAtScreen(x, y) {
        this._preparePickerBuffer();
        const hits = await this.picker.getSelectionAsync(x, y);
        let picked = null;
        for (const mi of hits) {
            const root = this._findEditableRoot(mi?.node);
            if (root) {
                picked = root;
                break;
            }
        }
        this.select(picked);
    }

    /**
     * Picks the 3D world surface point under (offsetX, offsetY) with fallback to Y=0 floor plane.
     */
    async pickSurfaceWorldPoint(x, y) {
        this._preparePickerBuffer();

        try {
            const pt = await this.picker.getWorldPointAsync(x, y);
            if (pt && Number.isFinite(pt.x) && Number.isFinite(pt.y) && Number.isFinite(pt.z)) {
                return pt;
            }
        } catch {
            // Fallback to floor plane
        }

        const near = this.cameraEntity.camera.screenToWorld(x, y, this.cameraEntity.camera.nearClip);
        const far = this.cameraEntity.camera.screenToWorld(x, y, this.cameraEntity.camera.farClip);
        const dir = new pc.Vec3().sub2(far, near).normalize();
        const ray = new pc.Ray(near, dir);
        const floorPlane = new pc.Plane(new pc.Vec3(0, 1, 0), 0);
        const hit = new pc.Vec3();
        if (floorPlane.intersectsRay(ray, hit)) {
            return hit;
        }
        return new pc.Vec3(0, 0, 0);
    }

    select(entity) {
        this.selectedEntity = entity || null;
        this.reattachGizmo();
        this.onSelectionChange?.(this.selectedEntity);
    }

    reattachGizmo() {
        for (const g of Object.values(this.gizmos)) {
            g.detach();
        }
        if (this.selectedEntity && !this.selectedEntity.__meta?.locked && this.selectedEntity.enabled) {
            this.activeGizmo.coordSpace = this.coordSpace;
            this.activeGizmo.snap = this.snapEnabled;
            this.activeGizmo.snapIncrement = this.snapStep;
            this.activeGizmo.attach([this.selectedEntity]);
        }
    }

    setGizmoMode(mode) {
        if (!this.gizmos[mode]) return;
        this.activeGizmoName = mode;
        this.reattachGizmo();
    }

    setCoordSpace(space) {
        this.coordSpace = space === 'local' ? 'local' : 'world';
        this.reattachGizmo();
    }

    setSnap(enabled, step) {
        this.snapEnabled = !!enabled;
        if (typeof step === 'number' && step > 0) {
            this.snapStep = step;
        }
        this.reattachGizmo();
    }

    focusSelected() {
        if (!this.selectedEntity || !this.cameraControls) return;
        const box = computeEntityWorldBounds(this.selectedEntity);
        const center = box ? box.center : this.selectedEntity.getPosition();
        const radius = box ? Math.max(0.6, box.halfExtents.length() * 2.2) : 2.0;
        const dir = this.cameraEntity.forward.clone().mulScalar(-radius);
        this.cameraControls.reset(center, center.clone().add(dir));
    }
}

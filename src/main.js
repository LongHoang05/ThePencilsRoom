import * as pc from 'playcanvas';
import { CameraControls } from 'playcanvas/scripts/esm/camera-controls.mjs';
import { Grid } from 'playcanvas/scripts/esm/grid.mjs';
import { CAMERA_PRESETS } from './scene/workshopLayout.js';
import { buildWorkshopEnvironment } from './scene/workshopScene.js';
import { EditorHistory } from './editor/history.js';
import { SceneEditorController } from './editor/selectionAndGizmo.js';
import {
    clearLocalLayout,
    exportLayoutJson,
    loadLayoutFromLocal,
    saveLayoutToLocal,
    serializePropEntity,
    snapEntityBottomToY
} from './editor/storage.js';
import { createEditorUi } from './ui/editorUi.js';
import { instantiateFittedModel } from './utils/glbLoader.js';

async function bootstrap() {
    const loadingOverlay = document.getElementById('loading-overlay');
    const loadingText = document.getElementById('loading-text');
    const dropOverlay = document.getElementById('drop-overlay');
    const dropBadgeText = document.getElementById('drop-badge-text');
    const canvas = document.getElementById('pc-canvas');
    const viewportWrap = document.getElementById('viewport-wrap');

    const manifestRes = await fetch('/models/manifest.json');
    const manifest = await manifestRes.json();
    const manifestMap = new Map(manifest.map((item) => [item.id, item]));

    const app = new pc.Application(canvas, {
        mouse: new pc.Mouse(canvas),
        touch: new pc.TouchDevice(canvas),
        keyboard: new pc.Keyboard(window)
    });
    app.setCanvasFillMode(pc.FILLMODE_NONE);
    app.setCanvasResolution(pc.RESOLUTION_AUTO);

    const resizeCanvas = () => {
        const w = Math.max(1, viewportWrap.clientWidth);
        const h = Math.max(1, viewportWrap.clientHeight);
        app.resizeCanvas(w, h);
    };
    window.addEventListener('resize', resizeCanvas);
    resizeCanvas();
    app.start();

    // Camera Entity
    const cameraEntity = new pc.Entity('EditorCamera');
    cameraEntity.addComponent('camera', {
        clearColor: new pc.Color(0.06, 0.07, 0.085),
        fov: 55,
        nearClip: 0.05,
        farClip: 120,
        toneMapping: pc.TONEMAP_ACES
    });
    const presetOverview = CAMERA_PRESETS.overview;
    cameraEntity.setPosition(...presetOverview.position);
    cameraEntity.lookAt(...presetOverview.focus);
    app.root.addChild(cameraEntity);

    // 1-meter alignment grid
    const gridEntity = new pc.Entity('FloorGrid');
    gridEntity.setPosition(0, 0.002, 0);
    gridEntity.setLocalScale(28, 1, 20);
    gridEntity.addComponent('script');
    gridEntity.script.create(Grid, {
        properties: {
            spacing: 1,
            subdivisions: 1,
            infinite: false,
            showAxes: true,
            depthOffset: 0.001,
            majorLineColor: new pc.Color(0.82, 0.78, 0.68, 0.20),
            minorLineColor: new pc.Color(0.60, 0.62, 0.65, 0.12)
        }
    });
    app.root.addChild(gridEntity);

    let ui = null;
    const history = new EditorHistory(60, () => ui?.refreshHistoryButtons());

    // Create Gizmo Layer & Editor Controller BEFORE CameraControls so gizmo captures pointerdown cleanly
    // First create CameraControls disabled? No, instantiate SceneEditorController first, then attach CameraControls!
    const cameraPlaceholder = { enabled: true, reset: () => {} };
    const editor = new SceneEditorController({
        app,
        canvas,
        cameraEntity,
        cameraControls: cameraPlaceholder,
        history,
        ignoreEntities: [gridEntity],
        onSelectionChange: (ent) => {
            ui?.refreshInspector(ent);
            ui?.renderHierarchy();
        },
        onTransformChange: (ent, committed) => {
            ui?.syncInspectorValues(ent);
            if (committed) scheduleAutoSave();
        }
    });

    cameraEntity.addComponent('script');
    const cameraControls = cameraEntity.script.create(CameraControls, {
        properties: {
            focusPoint: new pc.Vec3(...presetOverview.focus),
            enableOrbit: true,
            enableFly: true,
            enablePan: true,
            leftButton: 'orbit',
            middleButton: 'pan',
            rightButton: 'orbit',
            moveSpeed: 6,
            moveFastSpeed: 13,
            moveSlowSpeed: 2.5,
            zoomSpeed: 0.004,
            rotateSpeed: 0.22,
            pitchRange: new pc.Vec2(-89, 89),
            zoomRange: new pc.Vec2(0.4, 40)
        }
    });
    editor.cameraControls = cameraControls;

    // Disable browser context menu on right-click look/orbit & avoid camera fly while typing or right-mouse flying
    canvas.addEventListener('contextmenu', (e) => e.preventDefault());

    let rightMouseHeld = false;
    window.addEventListener('pointerdown', (e) => {
        if (e.button === 2 && e.target === canvas) rightMouseHeld = true;
    });
    window.addEventListener('pointerup', (e) => {
        if (e.button === 2) rightMouseHeld = false;
    });
    document.addEventListener('focusin', (e) => {
        const tag = e.target?.tagName;
        if (tag === 'INPUT' || tag === 'TEXTAREA' || tag === 'SELECT') {
            cameraControls.enabled = false;
        }
    });
    document.addEventListener('focusout', (e) => {
        const tag = e.target?.tagName;
        if (tag === 'INPUT' || tag === 'TEXTAREA' || tag === 'SELECT') {
            cameraControls.enabled = true;
        }
    });

    // Build Underground Workshop Architecture + Lights
    const workshop = await buildWorkshopEnvironment(app, (done, total) => {
        loadingText.textContent = `Đang nạp mô hình xưởng (${done}/${total})...`;
    });

    let saveTimer = null;
    function scheduleAutoSave() {
        ui?.markSaveStatus('Đang lưu...');
        clearTimeout(saveTimer);
        saveTimer = setTimeout(() => {
            const ok = saveLayoutToLocal(workshop.propsGroup);
            ui?.markSaveStatus(ok ? 'Đã lưu tự động' : 'Lỗi lưu');
        }, 350);
    }

    async function spawnSerializedProp(spec, recordUndo = false) {
        const entry = manifestMap.get(spec.modelId);
        if (!entry) return null;
        const fit = spec.fitConfig || { targetSize: entry.defaultSize };
        const ent = await instantiateFittedModel(app, {
            url: entry.url,
            name: spec.name || entry.label,
            targetSize: fit.targetSize ?? entry.defaultSize,
            heightOnly: !!fit.heightOnly,
            exactSize: fit.exactSize || null,
            position: spec.pos || [0, 0, 0],
            rotation: spec.rot || [0, 0, 0],
            scale: spec.scale || [1, 1, 1],
            metadata: {
                modelId: entry.id,
                label: spec.name || entry.label,
                tris: entry.tris,
                locked: !!spec.locked,
                fitConfig: fit
            }
        });
        if (spec.visible === false) ent.enabled = false;
        workshop.propsGroup.addChild(ent);

        if (recordUndo) {
            history.push({
                undo: () => {
                    if (editor.selectedEntity === ent) editor.select(null);
                    ent.enabled = false;
                    workshop.propsGroup.removeChild(ent);
                    ui?.renderHierarchy();
                    scheduleAutoSave();
                },
                redo: () => {
                    ent.enabled = true;
                    workshop.propsGroup.addChild(ent);
                    editor.select(ent);
                    ui?.renderHierarchy();
                    scheduleAutoSave();
                }
            });
        }

        ui?.renderHierarchy();
        scheduleAutoSave();
        return ent;
    }

    async function spawnAndGroundModel(modelId, worldPoint) {
        const entry = manifestMap.get(modelId);
        if (!entry) return null;
        const ent = await spawnSerializedProp({
            modelId: entry.id,
            name: entry.label,
            pos: [worldPoint.x, worldPoint.y, worldPoint.z],
            rot: [0, 0, 0],
            scale: [1, 1, 1],
            fitConfig: { targetSize: entry.defaultSize }
        }, true);
        if (ent) {
            snapEntityBottomToY(ent, worldPoint.y);
            editor.select(ent);
        }
        return ent;
    }

    const actions = {
        onCatalogDragStart(item) {
            dropBadgeText.textContent = `Thả để đặt "${item.label}" vào xưởng`;
            dropOverlay.classList.remove('hidden');
        },
        onCatalogDragEnd() {
            dropOverlay.classList.add('hidden');
        },
        async spawnAtCameraTarget(modelId) {
            const target = cameraControls.focusPoint ? cameraControls.focusPoint.clone() : new pc.Vec3(0, 0, 0);
            target.y = Math.max(0, Math.min(0.85, target.y));
            // Pick actual surface near screen center if possible
            const hit = await editor.pickSurfaceWorldPoint(
                Math.floor(canvas.clientWidth * 0.5),
                Math.floor(canvas.clientHeight * 0.55)
            );
            await spawnAndGroundModel(modelId, hit || target);
        },
        applyCameraPreset(key) {
            const preset = CAMERA_PRESETS[key];
            if (!preset) return;
            cameraControls.reset(
                new pc.Vec3(...preset.focus),
                new pc.Vec3(...preset.position)
            );
        },
        setGridVisible(visible) {
            gridEntity.enabled = !!visible;
        },
        scheduleAutoSave,
        snapSelectedToFloor() {
            const ent = editor.selectedEntity;
            if (!ent || ent.__meta?.locked) return;
            const prev = ent.getPosition().clone();
            snapEntityBottomToY(ent, 0);
            const next = ent.getPosition().clone();
            editor.reattachGizmo();
            ui?.syncInspectorValues(ent);
            history.push({
                undo: () => {
                    ent.setPosition(prev);
                    editor.reattachGizmo();
                    ui?.syncInspectorValues(ent);
                    scheduleAutoSave();
                },
                redo: () => {
                    ent.setPosition(next);
                    editor.reattachGizmo();
                    ui?.syncInspectorValues(ent);
                    scheduleAutoSave();
                }
            });
            scheduleAutoSave();
        },
        resetSelectedRotation() {
            const ent = editor.selectedEntity;
            if (!ent || ent.__meta?.locked) return;
            const prev = ent.getEulerAngles().clone();
            ent.setEulerAngles(0, 0, 0);
            editor.reattachGizmo();
            ui?.syncInspectorValues(ent);
            history.push({
                undo: () => {
                    ent.setEulerAngles(prev);
                    editor.reattachGizmo();
                    ui?.syncInspectorValues(ent);
                    scheduleAutoSave();
                },
                redo: () => {
                    ent.setEulerAngles(0, 0, 0);
                    editor.reattachGizmo();
                    ui?.syncInspectorValues(ent);
                    scheduleAutoSave();
                }
            });
            scheduleAutoSave();
        },
        rotateSelectedY90() {
            const ent = editor.selectedEntity;
            if (!ent || ent.__meta?.locked) return;
            const prev = ent.getEulerAngles().clone();
            ent.setEulerAngles(prev.x, (prev.y + 90) % 360, prev.z);
            const next = ent.getEulerAngles().clone();
            editor.reattachGizmo();
            ui?.syncInspectorValues(ent);
            history.push({
                undo: () => {
                    ent.setEulerAngles(prev);
                    editor.reattachGizmo();
                    ui?.syncInspectorValues(ent);
                    scheduleAutoSave();
                },
                redo: () => {
                    ent.setEulerAngles(next);
                    editor.reattachGizmo();
                    ui?.syncInspectorValues(ent);
                    scheduleAutoSave();
                }
            });
            scheduleAutoSave();
        },
        async duplicateSelected() {
            const ent = editor.selectedEntity;
            if (!ent || !ent.__meta?.modelId) return;
            const spec = serializePropEntity(ent);
            spec.pos[0] += 0.35;
            spec.pos[2] += 0.35;
            spec.name = `${ent.name} (bản sao)`;
            spec.locked = false;
            const copy = await spawnSerializedProp(spec, true);
            if (copy) editor.select(copy);
        },
        toggleSelectedLock() {
            const ent = editor.selectedEntity;
            if (!ent || !ent.__meta) return;
            ent.__meta.locked = !ent.__meta.locked;
            editor.reattachGizmo();
            ui?.refreshInspector(ent);
            ui?.renderHierarchy();
            scheduleAutoSave();
        },
        deleteSelected() {
            const ent = editor.selectedEntity;
            if (!ent || ent.__meta?.isArchitecture) return;
            editor.select(null);
            workshop.propsGroup.removeChild(ent);
            history.push({
                undo: () => {
                    workshop.propsGroup.addChild(ent);
                    editor.select(ent);
                    ui?.renderHierarchy();
                    scheduleAutoSave();
                },
                redo: () => {
                    if (editor.selectedEntity === ent) editor.select(null);
                    workshop.propsGroup.removeChild(ent);
                    ui?.renderHierarchy();
                    scheduleAutoSave();
                }
            });
            ui?.renderHierarchy();
            scheduleAutoSave();
        },
        clearAllProps() {
            if (!confirm('Xóa toàn bộ model đồ vật đặt trong xưởng (giữ lại khung tường sàn)?')) return;
            editor.select(null);
            for (const ch of [...workshop.propsGroup.children]) {
                ch.destroy();
            }
            history.clear();
            ui?.renderHierarchy();
            scheduleAutoSave();
        },
        async resetToDefault() {
            if (!confirm('Khôi phục toàn bộ bố cục gốc của xưởng The Pencil Room?')) return;
            loadingOverlay.classList.remove('hidden');
            loadingText.textContent = 'Đang khôi phục bố cục gốc...';
            clearLocalLayout();
            editor.select(null);
            for (const ch of [...workshop.propsGroup.children]) {
                ch.destroy();
            }
            history.clear();
            await workshop.populateDefaultProps(manifestMap);
            loadingOverlay.classList.add('hidden');
            ui?.renderHierarchy();
            scheduleAutoSave();
        },
        exportScene() {
            const data = exportLayoutJson(workshop.propsGroup);
            const blob = new Blob([JSON.stringify(data, null, 2)], { type: 'application/json' });
            const url = URL.createObjectURL(blob);
            const a = document.createElement('a');
            a.href = url;
            a.download = `the-pencil-room-layout-${new Date().toISOString().slice(0, 10)}.json`;
            a.click();
            URL.revokeObjectURL(url);
        },
        async importSceneFile(file) {
            try {
                const text = await file.text();
                const parsed = JSON.parse(text);
                if (!parsed || !Array.isArray(parsed.props)) {
                    alert('File JSON không đúng định dạng bố cục xưởng.');
                    return;
                }
                loadingOverlay.classList.remove('hidden');
                loadingText.textContent = `Đang nhập ${parsed.props.length} mô hình...`;
                editor.select(null);
                for (const ch of [...workshop.propsGroup.children]) {
                    ch.destroy();
                }
                history.clear();
                for (const item of parsed.props) {
                    await spawnSerializedProp(item, false);
                }
                loadingOverlay.classList.add('hidden');
                ui?.renderHierarchy();
                scheduleAutoSave();
            } catch (err) {
                loadingOverlay.classList.add('hidden');
                alert('Không đọc được file JSON: ' + err.message);
            }
        }
    };

    ui = createEditorUi({
        manifest,
        manifestMap,
        editor,
        history,
        workshop,
        propsGroup: workshop.propsGroup,
        actions
    });

    // Load saved layout from localStorage if present, otherwise populate default Workshop
    const savedLayout = loadLayoutFromLocal();
    if (savedLayout && savedLayout.props.length > 0) {
        loadingText.textContent = `Đang khôi phục bố cục đã lưu (${savedLayout.props.length} món)...`;
        for (let i = 0; i < savedLayout.props.length; i += 8) {
            await Promise.all(savedLayout.props.slice(i, i + 8).map((p) => spawnSerializedProp(p, false)));
        }
    } else {
        await workshop.populateDefaultProps(manifestMap);
        saveLayoutToLocal(workshop.propsGroup);
    }

    ui.renderHierarchy();
    loadingOverlay.classList.add('hidden');

    // Drag-and-Drop onto 3D Viewport
    viewportWrap.addEventListener('dragover', (e) => {
        e.preventDefault();
        e.dataTransfer.dropEffect = 'copy';
        dropOverlay.classList.remove('hidden');
    });

    viewportWrap.addEventListener('dragleave', (e) => {
        if (!viewportWrap.contains(e.relatedTarget)) {
            dropOverlay.classList.add('hidden');
        }
    });

    viewportWrap.addEventListener('drop', async (e) => {
        e.preventDefault();
        dropOverlay.classList.add('hidden');
        const modelId = e.dataTransfer.getData('application/x-pencil-model') || e.dataTransfer.getData('text/plain');
        if (!modelId || !manifestMap.has(modelId)) return;

        const rect = canvas.getBoundingClientRect();
        const x = Math.max(0, Math.min(rect.width - 1, e.clientX - rect.left));
        const y = Math.max(0, Math.min(rect.height - 1, e.clientY - rect.top));
        const hitPoint = await editor.pickSurfaceWorldPoint(x, y);
        await spawnAndGroundModel(modelId, hitPoint);
    });

    // Keyboard shortcuts (ignore while typing in inputs)
    window.addEventListener('keydown', (e) => {
        const tag = document.activeElement?.tagName;
        if (tag === 'INPUT' || tag === 'TEXTAREA' || tag === 'SELECT') return;

        const ctrl = e.ctrlKey || e.metaKey;
        const key = e.key.toLowerCase();

        if (ctrl && key === 'z') {
            e.preventDefault();
            if (e.shiftKey) history.redo();
            else history.undo();
            return;
        }
        if (ctrl && key === 'y') {
            e.preventDefault();
            history.redo();
            return;
        }
        if (ctrl && key === 'd') {
            e.preventDefault();
            actions.duplicateSelected();
            return;
        }

        if (key === 'w' && !rightMouseHeld) {
            editor.setGizmoMode('translate');
            ui.setGizmoButton('translate');
        } else if (key === 'e' && !rightMouseHeld) {
            editor.setGizmoMode('rotate');
            ui.setGizmoButton('rotate');
        } else if (key === 'r' && !rightMouseHeld) {
            editor.setGizmoMode('scale');
            ui.setGizmoButton('scale');
        } else if (key === 'x' && !rightMouseHeld) {
            const next = editor.coordSpace === 'world' ? 'local' : 'world';
            editor.setCoordSpace(next);
            ui.setSpaceLabel(next);
        } else if (key === 'g') {
            const next = !editor.snapEnabled;
            editor.setSnap(next);
            ui.setSnapActive(next);
        } else if (key === 'c') {
            ui.setCutawayActive(workshop.ceilingGroup.enabled);
        } else if (key === 'f') {
            editor.focusSelected();
        } else if (key === 'delete' || key === 'backspace') {
            actions.deleteSelected();
        } else if (key === 'escape') {
            editor.select(null);
        }
    });
}

bootstrap().catch((err) => {
    console.error('Bootstrap failed:', err);
    const loadingText = document.getElementById('loading-text');
    if (loadingText) {
        loadingText.textContent = 'Lỗi khởi tạo: ' + err.message;
    }
});

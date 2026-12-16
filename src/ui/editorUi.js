function normalizeText(str) {
    return (str || '')
        .toLowerCase()
        .normalize('NFD')
        .replace(/[\u0300-\u036f]/g, '')
        .replace(/đ/g, 'd');
}

function fmtNum(val, digits = 3) {
    const p = 10 ** digits;
    return String(Math.round(val * p) / p);
}

/**
 * Binds Left Catalog/Hierarchy, Top Toolbar, and Right Inspector panels.
 */
export function createEditorUi({
    manifest,
    manifestMap,
    editor,
    history,
    workshop,
    propsGroup,
    actions
}) {
    const els = {
        gizmoBtns: [...document.querySelectorAll('[data-gizmo]')],
        btnSpace: document.getElementById('btn-space'),
        spaceLabel: document.getElementById('space-label'),
        btnSnap: document.getElementById('btn-snap'),
        snapStep: document.getElementById('snap-step'),
        btnCutaway: document.getElementById('btn-cutaway'),
        btnUndo: document.getElementById('btn-undo'),
        btnRedo: document.getElementById('btn-redo'),
        camPreset: document.getElementById('camera-preset'),
        btnExport: document.getElementById('btn-export'),
        inputImport: document.getElementById('input-import'),
        btnReset: document.getElementById('btn-reset'),

        leftTabs: [...document.querySelectorAll('[data-lefttab]')],
        tabCatalog: document.getElementById('tab-catalog'),
        tabHierarchy: document.getElementById('tab-hierarchy'),
        catalogSearch: document.getElementById('catalog-search'),
        categoryPills: document.getElementById('category-pills'),
        catalogList: document.getElementById('catalog-list'),
        hierarchySearch: document.getElementById('hierarchy-search'),
        hierarchyList: document.getElementById('hierarchy-list'),
        btnClearProps: document.getElementById('btn-clear-props'),
        sceneCount: document.getElementById('scene-count'),
        statusStats: document.getElementById('status-stats'),
        statusSave: document.getElementById('status-save'),

        inspectorEmpty: document.getElementById('inspector-empty'),
        inspectorSelected: document.getElementById('inspector-selected'),
        envAmbient: document.getElementById('env-ambient'),
        envLamps: document.getElementById('env-lamps'),
        envGrid: document.getElementById('env-grid'),
        envArchPick: document.getElementById('env-arch-pick'),

        propName: document.getElementById('prop-name'),
        propModelId: document.getElementById('prop-model-id'),
        propTris: document.getElementById('prop-tris'),
        posX: document.getElementById('pos-x'),
        posY: document.getElementById('pos-y'),
        posZ: document.getElementById('pos-z'),
        rotX: document.getElementById('rot-x'),
        rotY: document.getElementById('rot-y'),
        rotZ: document.getElementById('rot-z'),
        sclX: document.getElementById('scl-x'),
        sclY: document.getElementById('scl-y'),
        sclZ: document.getElementById('scl-z'),
        scaleUniform: document.getElementById('scale-uniform'),

        btnSnapGround: document.getElementById('btn-snap-ground'),
        btnResetRot: document.getElementById('btn-reset-rot'),
        btnFocus: document.getElementById('btn-focus'),
        btnDuplicate: document.getElementById('btn-duplicate'),
        btnRot90: document.getElementById('btn-rot-90'),
        btnLock: document.getElementById('btn-lock'),
        btnDelete: document.getElementById('btn-delete')
    };

    let activeCategory = 'Tất cả';
    let cutawayEnabled = true;

    const categories = ['Tất cả', ...new Set(manifest.map((m) => m.category))];

    function renderCategories() {
        els.categoryPills.innerHTML = '';
        for (const cat of categories) {
            const btn = document.createElement('button');
            btn.className = `cat-pill${cat === activeCategory ? ' active' : ''}`;
            btn.textContent = cat;
            btn.addEventListener('click', () => {
                activeCategory = cat;
                renderCategories();
                renderCatalog();
            });
            els.categoryPills.appendChild(btn);
        }
    }

    function renderCatalog() {
        const q = normalizeText(els.catalogSearch.value);
        els.catalogList.innerHTML = '';

        const filtered = manifest.filter((item) => {
            if (activeCategory !== 'Tất cả' && item.category !== activeCategory) return false;
            if (!q) return true;
            return normalizeText(item.label).includes(q) || normalizeText(item.id).includes(q);
        });

        const frag = document.createDocumentFragment();
        for (const item of filtered) {
            const card = document.createElement('div');
            card.className = 'catalog-card';
            card.draggable = true;
            card.title = `Kéo thả vào phòng hoặc bấm đúp để đặt "${item.label}"`;

            card.innerHTML = `
                <div class="catalog-card-top">
                    <span class="catalog-title">${item.label}</span>
                    <button class="catalog-add-btn" type="button">+ Đặt</button>
                </div>
                <div class="catalog-meta">
                    <span>${item.id}</span>
                    <span>${item.tris.toLocaleString('en-US')} tris · ${item.optKB} KB</span>
                </div>
            `;

            card.addEventListener('dragstart', (e) => {
                e.dataTransfer.setData('application/x-pencil-model', item.id);
                e.dataTransfer.setData('text/plain', item.id);
                e.dataTransfer.effectAllowed = 'copy';
                actions.onCatalogDragStart(item);
            });

            card.addEventListener('dragend', () => {
                actions.onCatalogDragEnd();
            });

            card.addEventListener('dblclick', () => {
                actions.spawnAtCameraTarget(item.id);
            });

            card.querySelector('.catalog-add-btn').addEventListener('click', (e) => {
                e.stopPropagation();
                actions.spawnAtCameraTarget(item.id);
            });

            frag.appendChild(card);
        }
        els.catalogList.appendChild(frag);
    }

    function renderHierarchy() {
        const q = normalizeText(els.hierarchySearch.value);
        const items = propsGroup.children.filter((c) => c.__meta?.isEditableProp);
        els.sceneCount.textContent = String(items.length);
        els.statusStats.textContent = `${items.length} đối tượng`;

        els.hierarchyList.innerHTML = '';
        const frag = document.createDocumentFragment();
        for (const ent of items) {
            if (q && !normalizeText(ent.name).includes(q) && !normalizeText(ent.__meta?.modelId).includes(q)) {
                continue;
            }
            const row = document.createElement('div');
            row.className = `hierarchy-item${editor.selectedEntity === ent ? ' selected' : ''}`;
            const lockMark = ent.__meta?.locked ? '🔒 ' : '';
            row.innerHTML = `
                <span class="hierarchy-name">${lockMark}${ent.name}</span>
                <span class="hierarchy-badge">${ent.__meta?.modelId || ''}</span>
            `;
            row.addEventListener('click', () => editor.select(ent));
            row.addEventListener('dblclick', () => {
                editor.select(ent);
                editor.focusSelected();
            });
            frag.appendChild(row);
        }
        els.hierarchyList.appendChild(frag);
    }

    function syncInspectorValues(entity) {
        if (!entity) return;
        const p = entity.getPosition();
        const r = entity.getEulerAngles();
        const s = entity.getLocalScale();

        if (document.activeElement !== els.propName) els.propName.value = entity.name;
        if (document.activeElement !== els.posX) els.posX.value = fmtNum(p.x, 3);
        if (document.activeElement !== els.posY) els.posY.value = fmtNum(p.y, 3);
        if (document.activeElement !== els.posZ) els.posZ.value = fmtNum(p.z, 3);
        if (document.activeElement !== els.rotX) els.rotX.value = fmtNum(r.x, 1);
        if (document.activeElement !== els.rotY) els.rotY.value = fmtNum(r.y, 1);
        if (document.activeElement !== els.rotZ) els.rotZ.value = fmtNum(r.z, 1);
        if (document.activeElement !== els.sclX) els.sclX.value = fmtNum(s.x, 3);
        if (document.activeElement !== els.sclY) els.sclY.value = fmtNum(s.y, 3);
        if (document.activeElement !== els.sclZ) els.sclZ.value = fmtNum(s.z, 3);
    }

    function refreshInspector(entity) {
        if (!entity) {
            els.inspectorEmpty.classList.remove('hidden');
            els.inspectorSelected.classList.add('hidden');
            return;
        }
        els.inspectorEmpty.classList.add('hidden');
        els.inspectorSelected.classList.remove('hidden');

        const meta = entity.__meta || {};
        els.propModelId.textContent = meta.modelId || (meta.isArchitecture ? 'Kiến trúc' : 'Model');
        els.propTris.textContent = meta.tris ? `${meta.tris.toLocaleString('en-US')} tris` : 'Box';
        els.btnLock.classList.toggle('active', !!meta.locked);
        els.btnLock.textContent = meta.locked ? '🔓 Mở khóa' : '🔒 Khóa vị trí';

        const isArch = !!meta.isArchitecture;
        els.btnDuplicate.disabled = isArch;
        els.btnDelete.disabled = isArch;
        syncInspectorValues(entity);
    }

    function refreshHistoryButtons() {
        els.btnUndo.disabled = !history.canUndo();
        els.btnRedo.disabled = !history.canRedo();
    }

    function setGizmoButton(mode) {
        for (const btn of els.gizmoBtns) {
            btn.classList.toggle('active', btn.dataset.gizmo === mode);
        }
    }

    function setSpaceLabel(space) {
        els.spaceLabel.textContent = space === 'local' ? 'Local' : 'World';
        els.btnSpace.classList.toggle('active', space === 'local');
    }

    function setSnapActive(enabled) {
        els.btnSnap.classList.toggle('active', !!enabled);
    }

    function setCutawayActive(enabled) {
        cutawayEnabled = !!enabled;
        els.btnCutaway.classList.toggle('active', cutawayEnabled);
        workshop.setCeilingVisible(!cutawayEnabled);
    }

    function markSaveStatus(text) {
        els.statusSave.textContent = text;
    }

    // Tabs
    for (const tab of els.leftTabs) {
        tab.addEventListener('click', () => {
            for (const t of els.leftTabs) t.classList.toggle('active', t === tab);
            const target = tab.dataset.lefttab;
            els.tabCatalog.classList.toggle('active', target === 'catalog');
            els.tabHierarchy.classList.toggle('active', target === 'hierarchy');
        });
    }

    els.catalogSearch.addEventListener('input', renderCatalog);
    els.hierarchySearch.addEventListener('input', renderHierarchy);

    // Topbar tools
    for (const btn of els.gizmoBtns) {
        btn.addEventListener('click', () => {
            editor.setGizmoMode(btn.dataset.gizmo);
            setGizmoButton(btn.dataset.gizmo);
        });
    }

    els.btnSpace.addEventListener('click', () => {
        const next = editor.coordSpace === 'world' ? 'local' : 'world';
        editor.setCoordSpace(next);
        setSpaceLabel(next);
    });

    els.btnSnap.addEventListener('click', () => {
        const next = !editor.snapEnabled;
        editor.setSnap(next, Number(els.snapStep.value));
        setSnapActive(next);
    });

    els.snapStep.addEventListener('change', () => {
        editor.setSnap(editor.snapEnabled, Number(els.snapStep.value));
    });

    els.btnCutaway.addEventListener('click', () => setCutawayActive(!cutawayEnabled));
    els.btnUndo.addEventListener('click', () => history.undo());
    els.btnRedo.addEventListener('click', () => history.redo());
    els.camPreset.addEventListener('change', () => actions.applyCameraPreset(els.camPreset.value));
    els.btnExport.addEventListener('click', () => actions.exportScene());
    els.inputImport.addEventListener('change', (e) => {
        const file = e.target.files?.[0];
        if (file) actions.importSceneFile(file);
        e.target.value = '';
    });
    els.btnReset.addEventListener('click', () => actions.resetToDefault());
    els.btnClearProps.addEventListener('click', () => actions.clearAllProps());

    // Environment controls
    const updateLighting = () => {
        workshop.setLightingScale(Number(els.envAmbient.value), Number(els.envLamps.value));
    };
    els.envAmbient.addEventListener('input', updateLighting);
    els.envLamps.addEventListener('input', updateLighting);
    els.envGrid.addEventListener('change', () => actions.setGridVisible(els.envGrid.checked));
    els.envArchPick.addEventListener('change', () => {
        editor.allowPickArchitecture = els.envArchPick.checked;
    });

    // Inspector transform inputs
    const readVec = (xEl, yEl, zEl, fallback) => [
        Number.isFinite(parseFloat(xEl.value)) ? parseFloat(xEl.value) : fallback.x,
        Number.isFinite(parseFloat(yEl.value)) ? parseFloat(yEl.value) : fallback.y,
        Number.isFinite(parseFloat(zEl.value)) ? parseFloat(zEl.value) : fallback.z
    ];

    const bindVecInputs = (inputs, getter, setter) => {
        for (let idx = 0; idx < inputs.length; idx++) {
            inputs[idx].addEventListener('change', () => {
                const ent = editor.selectedEntity;
                if (!ent || ent.__meta?.locked) {
                    syncInspectorValues(ent);
                    return;
                }
                const prev = getter(ent).clone();
                let nextVals = readVec(inputs[0], inputs[1], inputs[2], prev);
                if (inputs === scaleInputs && els.scaleUniform.checked) {
                    const prevArr = [prev.x, prev.y, prev.z];
                    const base = Math.max(0.001, prevArr[idx]);
                    const ratio = Math.max(0.01, nextVals[idx]) / base;
                    nextVals = [prev.x * ratio, prev.y * ratio, prev.z * ratio];
                }
                const nextVec = new prev.constructor(nextVals[0], nextVals[1], nextVals[2]);
                setter(ent, nextVec);
                editor.reattachGizmo();
                syncInspectorValues(ent);
                history.push({
                    undo: () => {
                        setter(ent, prev);
                        editor.reattachGizmo();
                        syncInspectorValues(ent);
                        actions.scheduleAutoSave();
                    },
                    redo: () => {
                        setter(ent, nextVec);
                        editor.reattachGizmo();
                        syncInspectorValues(ent);
                        actions.scheduleAutoSave();
                    }
                });
                actions.scheduleAutoSave();
            });
        }
    };

    const posInputs = [els.posX, els.posY, els.posZ];
    const rotInputs = [els.rotX, els.rotY, els.rotZ];
    const scaleInputs = [els.sclX, els.sclY, els.sclZ];

    bindVecInputs(posInputs, (e) => e.getPosition(), (e, v) => e.setPosition(v));
    bindVecInputs(rotInputs, (e) => e.getEulerAngles(), (e, v) => e.setEulerAngles(v));
    bindVecInputs(scaleInputs, (e) => e.getLocalScale(), (e, v) => {
        e.setLocalScale(Math.max(0.01, v.x), Math.max(0.01, v.y), Math.max(0.01, v.z));
    });

    els.propName.addEventListener('change', () => {
        const ent = editor.selectedEntity;
        if (!ent) return;
        const clean = els.propName.value.trim() || ent.name;
        ent.name = clean;
        if (ent.__meta) ent.__meta.label = clean;
        renderHierarchy();
        actions.scheduleAutoSave();
    });

    els.btnSnapGround.addEventListener('click', () => actions.snapSelectedToFloor());
    els.btnResetRot.addEventListener('click', () => actions.resetSelectedRotation());
    els.btnFocus.addEventListener('click', () => editor.focusSelected());
    els.btnDuplicate.addEventListener('click', () => actions.duplicateSelected());
    els.btnRot90.addEventListener('click', () => actions.rotateSelectedY90());
    els.btnLock.addEventListener('click', () => actions.toggleSelectedLock());
    els.btnDelete.addEventListener('click', () => actions.deleteSelected());

    renderCategories();
    renderCatalog();
    renderHierarchy();

    return {
        renderHierarchy,
        refreshInspector,
        syncInspectorValues,
        refreshHistoryButtons,
        setGizmoButton,
        setSpaceLabel,
        setSnapActive,
        setCutawayActive,
        markSaveStatus,
        getManifestEntry: (id) => manifestMap.get(id)
    };
}

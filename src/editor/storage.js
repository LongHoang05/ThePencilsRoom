import * as pc from 'playcanvas';
import { computeEntityWorldBounds } from '../utils/glbLoader.js';

const STORAGE_KEY = 'the_pencils_room_web_layout_v1';

/**
 * Serializes a single editable entity into plain JSON.
 */
export function serializePropEntity(entity) {
    const pos = entity.getPosition();
    const rot = entity.getEulerAngles();
    const scl = entity.getLocalScale();
    const meta = entity.__meta || {};
    return {
        modelId: meta.modelId,
        name: entity.name,
        pos: [round3(pos.x), round3(pos.y), round3(pos.z)],
        rot: [round2(rot.x), round2(rot.y), round2(rot.z)],
        scale: [round3(scl.x), round3(scl.y), round3(scl.z)],
        locked: !!meta.locked,
        visible: entity.enabled,
        fitConfig: meta.fitConfig || null
    };
}

function round3(n) {
    return Math.round(n * 1000) / 1000;
}

function round2(n) {
    return Math.round(n * 100) / 100;
}

export function exportLayoutJson(propsGroup) {
    const items = [];
    for (const child of propsGroup.children) {
        if (child.__meta?.modelId) {
            items.push(serializePropEntity(child));
        }
    }
    return {
        version: 1,
        scene: 'ThePencilRoom_UndergroundWorkshop',
        savedAt: new Date().toISOString(),
        props: items
    };
}

export function saveLayoutToLocal(propsGroup) {
    try {
        const payload = exportLayoutJson(propsGroup);
        localStorage.setItem(STORAGE_KEY, JSON.stringify(payload));
        return true;
    } catch {
        return false;
    }
}

export function loadLayoutFromLocal() {
    try {
        const raw = localStorage.getItem(STORAGE_KEY);
        if (!raw) return null;
        const parsed = JSON.parse(raw);
        if (!parsed || !Array.isArray(parsed.props)) return null;
        return parsed;
    } catch {
        return null;
    }
}

export function clearLocalLayout() {
    localStorage.removeItem(STORAGE_KEY);
}

/**
 * Computes the world-space bottom Y offset relative to entity.getPosition().y
 * so the entity can be snapped cleanly onto any surface Y.
 */
export function snapEntityBottomToY(entity, targetY) {
    const box = computeEntityWorldBounds(entity);
    if (!box) {
        const p = entity.getPosition();
        entity.setPosition(p.x, targetY, p.z);
        return;
    }
    const minY = box.center.y - box.halfExtents.y;
    const p = entity.getPosition();
    entity.setPosition(p.x, p.y + (targetY - minY), p.z);
}

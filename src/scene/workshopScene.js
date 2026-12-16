import * as pc from 'playcanvas';
import { WORKSHOP_BOXES, WORKSHOP_LIGHTS, WORKSHOP_DEFAULT_PROPS } from './workshopLayout.js';
import { instantiateFittedModel, loadTexture } from '../utils/glbLoader.js';

function makeStdMat(colorHex, opts = {}) {
    const mat = new pc.StandardMaterial();
    mat.diffuse.fromString(colorHex);
    mat.metalness = opts.metalness ?? 0;
    mat.gloss = opts.gloss ?? 0.25;
    mat.useMetalness = true;
    if (opts.emissiveHex) {
        mat.emissive.fromString(opts.emissiveHex);
        mat.emissiveIntensity = opts.emissiveIntensity ?? 1.2;
    }
    if (opts.diffuseMap) {
        mat.diffuseMap = opts.diffuseMap;
        if (opts.tiling) {
            mat.diffuseMapTiling.set(opts.tiling[0], opts.tiling[1]);
        }
    }
    if (opts.normalMap) {
        mat.normalMap = opts.normalMap;
        mat.bumpiness = opts.bumpiness ?? 0.7;
        if (opts.tiling) {
            mat.normalMapTiling.set(opts.tiling[0], opts.tiling[1]);
        }
    }
    mat.update();
    return mat;
}

/**
 * Builds the Underground Workshop architecture shell, lighting, and default props.
 */
export async function buildWorkshopEnvironment(app, onProgress) {
    const archRoot = new pc.Entity('Workshop_Architecture');
    const ceilingGroup = new pc.Entity('Workshop_Ceiling_Cutaway');
    const lightsGroup = new pc.Entity('Workshop_Lights');
    const propsGroup = new pc.Entity('Workshop_Props');

    app.root.addChild(archRoot);
    app.root.addChild(ceilingGroup);
    app.root.addChild(lightsGroup);
    app.root.addChild(propsGroup);

    // Load concrete/wood/hazard textures
    const [texFloor, texWall, texWallNrm, texHazard] = await Promise.all([
        loadTexture(app, '/textures/concrete_floor.webp'),
        loadTexture(app, '/textures/concrete_wall.webp'),
        loadTexture(app, '/textures/concrete_wall_nrm.png'),
        loadTexture(app, '/textures/hazard_stripe.png')
    ]);

    const materials = {
        concreteFloor: makeStdMat('#8c8b85', { gloss: 0.24, diffuseMap: texFloor, tiling: [4, 4] }),
        concreteDark: makeStdMat('#64635f', { gloss: 0.16, diffuseMap: texWall, tiling: [3, 3] }),
        concreteWall: makeStdMat('#8d8b84', { gloss: 0.14, diffuseMap: texWall, normalMap: texWallNrm, tiling: [2, 1] }),
        ceiling: makeStdMat('#5e5e5a', { gloss: 0.10, diffuseMap: texWall, tiling: [5, 3] }),
        beamSteel: makeStdMat('#292b2e', { metalness: 0.65, gloss: 0.35 }),
        baseboard: makeStdMat('#383a3c', { gloss: 0.18 }),
        dormFrame: makeStdMat('#323438', { metalness: 0.55, gloss: 0.35 }),
        steel: makeStdMat('#989ea4', { metalness: 0.78, gloss: 0.68 }),
        darkSteel: makeStdMat('#32363c', { metalness: 0.65, gloss: 0.45 }),
        oak: makeStdMat('#8a5a33', { gloss: 0.36 }),
        paper: makeStdMat('#d8cdb4', { gloss: 0.16 }),
        bedFabric: makeStdMat('#5b6e7a', { gloss: 0.15 }),
        militaryGreen: makeStdMat('#3d4d38', { gloss: 0.25 }),
        cardboard: makeStdMat('#9e8057', { gloss: 0.18 }),
        yellowLine: makeStdMat('#ad8f33', { gloss: 0.15 }),
        hazard: makeStdMat('#ffffff', { gloss: 0.18, diffuseMap: texHazard, tiling: [12, 1] }),
        redGlow: makeStdMat('#c02820', { emissiveHex: '#dd261c', emissiveIntensity: 1.5, gloss: 0.5 }),
        screenGlow: makeStdMat('#142e24', { emissiveHex: '#195738', emissiveIntensity: 1.1, gloss: 0.7 })
    };

    const spawnBox = (def, parent) => {
        const ent = new pc.Entity(def.name);
        ent.addComponent('render', {
            type: 'box',
            material: materials[def.mat] || materials.concreteWall,
            castShadows: def.group !== 'ceiling',
            receiveShadows: true
        });
        ent.setPosition(def.pos[0], def.pos[1], def.pos[2]);
        if (def.rot) {
            ent.setEulerAngles(def.rot[0], def.rot[1], def.rot[2]);
        }
        ent.setLocalScale(def.size[0], def.size[1], def.size[2]);
        ent.__meta = {
            isArchitecture: true,
            isCeiling: def.group === 'ceiling',
            locked: true,
            label: def.name
        };
        parent.addChild(ent);
        return ent;
    };

    for (const box of WORKSHOP_BOXES) {
        spawnBox(box, box.group === 'ceiling' ? ceilingGroup : archRoot);
    }

    // 12 Stairwell Steps climbing +X inside Stairwell (East-South)
    for (let si = 0; si < 12; si++) {
        spawnBox({
            name: `StairStep_${si}`,
            pos: [6.35 + si * 0.34, 0.14 + si * 0.25, 1.60],
            size: [0.36, 0.25, 1.72],
            mat: 'concreteDark',
            group: 'arch'
        }, archRoot);
    }

    // 4 Bunk Corner Steel Posts
    for (const px of [-0.52, 0.52]) {
        for (const pz of [-1.02, 1.02]) {
            spawnBox({
                name: `BunkPost_${px}_${pz}`,
                pos: [-9.55 + px, 1.02, 1.20 + pz],
                size: [0.06, 2.04, 0.06],
                mat: 'steel',
                group: 'arch'
            }, archRoot);
        }
    }

    // Ambient + Overhead Fill + Workshop Lights
    app.scene.ambientLight.set(0.32, 0.31, 0.28);
    app.scene.exposure = 1.15;

    const dirLight = new pc.Entity('Workshop_KeyFill');
    dirLight.addComponent('light', {
        type: 'directional',
        color: new pc.Color(0.95, 0.92, 0.86),
        intensity: 0.72,
        castShadows: true,
        shadowBias: 0.25,
        normalOffsetBias: 0.04,
        shadowDistance: 28,
        shadowResolution: 2048
    });
    dirLight.setEulerAngles(55, 32, 0);
    lightsGroup.addChild(dirLight);

    const lampEntities = [];
    for (const lDef of WORKSHOP_LIGHTS) {
        const lEnt = new pc.Entity(lDef.name);
        lEnt.addComponent('light', {
            type: lDef.type,
            color: new pc.Color(lDef.color[0], lDef.color[1], lDef.color[2]),
            intensity: lDef.intensity,
            range: lDef.range,
            outerConeAngle: lDef.outerCone ?? 45,
            innerConeAngle: lDef.innerCone ?? 25,
            castShadows: !!lDef.shadows,
            shadowBias: 0.2,
            normalOffsetBias: 0.03
        });
        lEnt.setPosition(lDef.pos[0], lDef.pos[1], lDef.pos[2]);
        if (lDef.rot) {
            lEnt.setEulerAngles(lDef.rot[0], lDef.rot[1], lDef.rot[2]);
        }
        lEnt.__baseIntensity = lDef.intensity;
        lightsGroup.addChild(lEnt);
        lampEntities.push(lEnt);
    }

    // Default Cutaway ON so top-down editing is unobstructed right away
    ceilingGroup.enabled = false;

    const setCeilingVisible = (visible) => {
        ceilingGroup.enabled = visible;
    };

    const setLightingScale = (ambientScale, lampScale) => {
        app.scene.ambientLight.set(0.32 * ambientScale, 0.31 * ambientScale, 0.28 * ambientScale);
        dirLight.light.intensity = 0.72 * ambientScale;
        for (const le of lampEntities) {
            le.light.intensity = le.__baseIntensity * lampScale;
        }
    };

    const spawnPropFromPreset = async (item, manifestMap) => {
        const entry = manifestMap.get(item.id);
        if (!entry) return null;
        try {
            const ent = await instantiateFittedModel(app, {
                url: entry.url,
                name: item.name || entry.label,
                targetSize: item.targetSize ?? entry.defaultSize,
                heightOnly: !!item.heightOnly,
                exactSize: item.exactSize || null,
                position: item.pos,
                rotation: item.rot || [0, 0, 0],
                scale: item.scale || null,
                metadata: {
                    modelId: entry.id,
                    label: item.name || entry.label,
                    tris: entry.tris,
                    locked: false,
                    fitConfig: {
                        targetSize: item.targetSize ?? entry.defaultSize,
                        heightOnly: !!item.heightOnly,
                        exactSize: item.exactSize || null
                    }
                }
            });
            propsGroup.addChild(ent);
            return ent;
        } catch (err) {
            console.warn(`Skipped prop ${item.id}:`, err.message);
            return null;
        }
    };

    return {
        archRoot,
        ceilingGroup,
        propsGroup,
        setCeilingVisible,
        setLightingScale,
        async populateDefaultProps(manifestMap) {
            let loaded = 0;
            const batchSize = 8;
            for (let i = 0; i < WORKSHOP_DEFAULT_PROPS.length; i += batchSize) {
                const slice = WORKSHOP_DEFAULT_PROPS.slice(i, i + batchSize);
                await Promise.all(slice.map((item) => spawnPropFromPreset(item, manifestMap)));
                loaded += slice.length;
                if (onProgress) {
                    onProgress(loaded, WORKSHOP_DEFAULT_PROPS.length);
                }
            }
        }
    };
}

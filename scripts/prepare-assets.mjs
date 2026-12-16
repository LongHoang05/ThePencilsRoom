import fs from 'node:fs';
import { createRequire } from 'node:module';
import path from 'node:path';
import assimpjs from 'assimpjs';
import { MeshoptSimplifier } from 'meshoptimizer';
import { NodeIO } from '@gltf-transform/core';
import { ALL_EXTENSIONS } from '@gltf-transform/extensions';
import { dedup, prune, simplify, textureCompress, weld } from '@gltf-transform/functions';

const WEB_ROOT = path.resolve(import.meta.dirname, '..');
const requireFromNdarray = createRequire(path.join(WEB_ROOT, 'node_modules', 'ndarray-pixels', 'package.json'));
const sharp = requireFromNdarray('sharp');

const SOURCE_ROOT = 'E:/ThePencilsRoom/Assets';
const OUT_MODELS_DIR = path.join(WEB_ROOT, 'public', 'models');
const OUT_TEXTURES_DIR = path.join(WEB_ROOT, 'public', 'textures');

const HERO_1K_IDS = new Set([
    'SM_Env_Furnace',
    'SM_Env_WorkshopBench',
    'SM_Env_WorkshopTable',
    'SM_Station1_BenchVise',
    'SM_Station2_LeadExtruder',
    'SM_Station2_LeadFurnace',
    'SM_Station4_SandingMachine',
    'SM_Station6_PencilSharpener',
    'SM_Station7_ServiceHatch',
    'SM_St1_ToolPegboard',
    'SM_Basement_Son',
    'Right_Arm'
]);

const MODEL_META = {
    // Stations
    SM_Station1_BenchVise: { label: 'Ê-tô kẹp gỗ (Trạm 1)', category: 'Trạm chế tác', size: 0.48 },
    SM_Station_Vise: { label: 'Thân Ê-tô cũ', category: 'Trạm chế tác', size: 0.45 },
    SM_Vise_FrontJaw: { label: 'Hàm kẹp di động', category: 'Trạm chế tác', size: 0.30 },
    SM_Vise_DepthSlider: { label: 'Thanh đo độ sâu', category: 'Trạm chế tác', size: 0.18 },
    SM_Vise_DialNeedle: { label: 'Kim đồng hồ Ê-tô', category: 'Trạm chế tác', size: 0.12 },
    SM_Vise_DiegeticBoard: { label: 'Bảng đồng hồ Ê-tô', category: 'Trạm chế tác', size: 0.32 },
    SM_Station2_Mortar: { label: 'Cối trộn bột chì (Trạm 2)', category: 'Trạm chế tác', size: 0.24 },
    SM_Station2_LeadExtruder: { label: 'Máy đùn lõi chì (Trạm 2)', category: 'Trạm chế tác', size: 0.40 },
    SM_Station2_LeadFurnace: { label: 'Lò nung chì (cũ)', category: 'Trạm chế tác', size: 1.25 },
    SM_Env_Furnace: { label: 'Lò nung gạch công nghiệp', category: 'Trạm chế tác', size: 1.70 },
    SM_Env_BrickStove: { label: 'Bếp lò gạch', category: 'Trạm chế tác', size: 1.40 },
    SM_Env_CastIronStove: { label: 'Lò gang đúc', category: 'Trạm chế tác', size: 1.45 },
    SM_Furnace_TempGauge: { label: 'Đồng hồ nhiệt độ lò', category: 'Trạm chế tác', size: 0.26 },
    SM_Station3_GluePress: { label: 'Máy ép keo thủy lực (Trạm 3)', category: 'Trạm chế tác', size: 0.42 },
    SM_Tool_PressPlate: { label: 'Tấm ép keo', category: 'Trạm chế tác', size: 0.28 },
    SM_Station4_SandingMachine: { label: 'Máy tiện tròn bút (Trạm 4)', category: 'Trạm chế tác', size: 0.60 },
    SM_Station_SandWheel: { label: 'Bánh mài nhám', category: 'Trạm chế tác', size: 0.45 },
    SM_Tool_SandDrum: { label: 'Trống mài nhám', category: 'Trạm chế tác', size: 0.22 },
    SM_Station_PaintTray: { label: 'Khay sơn (Trạm 5)', category: 'Trạm chế tác', size: 0.46 },
    SM_Station6_PencilSharpener: { label: 'Máy gọt bút tay quay (Trạm 6)', category: 'Trạm chế tác', size: 0.24 },
    SM_Station_DeskSharpener: { label: 'Gọt bút để bàn', category: 'Trạm chế tác', size: 0.20 },
    SM_Station7_ServiceHatch: { label: 'Cửa giao hàng & chuông (Trạm 7)', category: 'Trạm chế tác', size: 1.15 },
    SM_Delivery_Chute: { label: 'Máng giao hàng', category: 'Trạm chế tác', size: 0.90 },

    // Furniture & Benches
    SM_Env_WorkshopTable: { label: 'Bàn thợ gỗ công nghiệp', category: 'Nội thất & Bàn', size: 2.15 },
    SM_Env_WorkshopBench: { label: 'Bàn inox Trạm 2', category: 'Nội thất & Bàn', size: 1.74 },
    SM_Chair_Industrial: { label: 'Ghế sắt công nghiệp', category: 'Nội thất & Bàn', size: 0.82 },
    SM_Dorm_Bed: { label: 'Giường sắt phòng nghỉ', category: 'Nội thất & Bàn', size: 2.00 },
    SM_Dorm_Locker: { label: 'Tủ đồ công nhân', category: 'Nội thất & Bàn', size: 1.85 },
    SM_Dorm_Nightstand: { label: 'Tủ đầu giường', category: 'Nội thất & Bàn', size: 0.72 },
    SM_Archive_Drawer: { label: 'Tủ hồ sơ thép', category: 'Nội thất & Bàn', size: 1.25 },
    SM_Archive_RustDrawer: { label: 'Ngăn kéo tem đỏ rỉ sét', category: 'Nội thất & Bàn', size: 1.15 },
    SM_Scrap_Bin: { label: 'Thùng phế liệu', category: 'Nội thất & Bàn', size: 0.72 },
    SM_Tool_Cart: { label: 'Xe đẩy dụng cụ', category: 'Nội thất & Bàn', size: 0.88 },
    SM_St1_ToolPegboard: { label: 'Bảng treo dụng cụ', category: 'Nội thất & Bàn', size: 1.12 },
    SM_Wall_PosterBoard: { label: 'Bảng thông báo xưởng', category: 'Nội thất & Bàn', size: 1.15 },
    SM_Quota_Board: { label: 'Bảng định mức Quota', category: 'Nội thất & Bàn', size: 1.25 },

    // Supplies & Crates
    SM_Supply_WoodCrate: { label: 'Thùng gỗ nguyên liệu', category: 'Vật tư & Thùng', size: 0.84 },
    SM_Supply_WoodenCrate: { label: 'Khay gỗ đựng tẩy & vòng', category: 'Vật tư & Thùng', size: 0.75 },
    SM_Supply_FerruleBox: { label: 'Hộp vòng đồng & tẩy', category: 'Vật tư & Thùng', size: 0.65 },
    SM_Supply_GraphiteBarrel: { label: 'Phuy bột than chì', category: 'Vật tư & Thùng', size: 0.88 },
    SM_Supply_ClayBarrel: { label: 'Thùng đất sét lớn', category: 'Vật tư & Thùng', size: 0.82 },
    SM_Supply_ClayBucket: { label: 'Xô đất sét ướt + mái chèo', category: 'Vật tư & Thùng', size: 0.55 },
    SM_Supply_WaterBucket: { label: 'Xô nước kim loại', category: 'Vật tư & Thùng', size: 0.38 },
    SM_Supply_WaterJerrycan: { label: 'Can nhựa nước xanh', category: 'Vật tư & Thùng', size: 0.42 },
    SM_Box07_Sealed: { label: 'Hộp #07 niêm phong', category: 'Vật tư & Thùng', size: 0.85 },
    SM_St1_CornerCrate: { label: 'Thùng gỗ góc tường', category: 'Vật tư & Thùng', size: 0.78 },
    SM_St1_SlattedCrate: { label: 'Thùng nan gỗ thưa', category: 'Vật tư & Thùng', size: 0.72 },
    SM_St1_ToolboxChest: { label: 'Hòm đồ nghề kim loại', category: 'Vật tư & Thùng', size: 0.46 },
    SM_St1_WoodPallet: { label: 'Pallet gỗ (Trạm 1)', category: 'Vật tư & Thùng', size: 1.08 },
    SM_St1_WoodPlank: { label: 'Thanh gỗ tuyết tùng', category: 'Vật tư & Thùng', size: 0.62 },
    SM_Wood_Pallet: { label: 'Pallet gỗ chuẩn', category: 'Vật tư & Thùng', size: 1.15 },
    SM_Timber_Stack: { label: 'Chồng gỗ xẻ', category: 'Vật tư & Thùng', size: 0.85 },
    SM_Env_WoodLogStack: { label: 'Khúc củi đốt lò', category: 'Vật tư & Thùng', size: 0.48 },
    SM_St2_BurlapSack: { label: 'Bao tải bố', category: 'Vật tư & Thùng', size: 0.65 },
    SM_St2_LeadBakingTray: { label: 'Khay gốm nung lõi chì', category: 'Vật tư & Thùng', size: 0.38 },
    SM_Material_LeadBakingTray: { label: 'Khay nung lõi chì (mẫu)', category: 'Vật tư & Thùng', size: 0.38 },

    // Tools & Pencils
    SM_St1_ChiselSet: { label: 'Bộ đục gỗ Trạm 1', category: 'Dụng cụ & Bút chì', size: 0.30 },
    SM_Tool_WoodcarvingGouge: { label: 'Dao đục rãnh gỗ', category: 'Dụng cụ & Bút chì', size: 0.28 },
    SM_Tool_GrooveKnife: { label: 'Dao rọc rãnh', category: 'Dụng cụ & Bút chì', size: 0.25 },
    SM_Tool_MortarPestle: { label: 'Chày giã bột', category: 'Dụng cụ & Bút chì', size: 0.22 },
    SM_Tool_PowderScoop: { label: 'Xẻng xúc bột', category: 'Dụng cụ & Bút chì', size: 0.32 },
    SM_Tool_WaterLadle: { label: 'Muôi đồng múc nước', category: 'Dụng cụ & Bút chì', size: 0.28 },
    SM_St2_FurnaceTongsGloves: { label: 'Kìm rèn & găng tay chịu nhiệt', category: 'Dụng cụ & Bút chì', size: 0.68 },
    SM_Tool_GlueBottle: { label: 'Lọ keo thủy tinh cũ', category: 'Dụng cụ & Bút chì', size: 0.15 },
    SM_Tool_PaintBrush: { label: 'Cọ sơn', category: 'Dụng cụ & Bút chì', size: 0.18 },
    SM_Tool_PaintCan: { label: 'Hũ sơn màu', category: 'Dụng cụ & Bút chì', size: 0.12 },
    SM_Tool_SharpenerCrank: { label: 'Tay quay máy gọt', category: 'Dụng cụ & Bút chì', size: 0.20 },
    SM_Inspect_Lamp: { label: 'Đèn soi bàn kiểm tra', category: 'Dụng cụ & Bút chì', size: 0.44 },
    SM_Inspect_Loupe: { label: 'Kính lúp soi bút', category: 'Dụng cụ & Bút chì', size: 0.25 },
    SM_St1_DeskLamp: { label: 'Đèn bàn kẹp kim loại', category: 'Dụng cụ & Bút chì', size: 0.72 },
    SM_Workbench_Lamp: { label: 'Đèn kẹp bàn hoàn thiện', category: 'Dụng cụ & Bút chì', size: 0.56 },

    // Architecture & Clutter
    SM_Concrete_Pillar: { label: 'Cột bê tông', category: 'Kiến trúc & Clutter', size: 2.50 },
    SM_Door_Corridor: { label: 'Cửa thép hành lang', category: 'Kiến trúc & Clutter', size: 2.05 },
    SM_Hatch_Basement: { label: 'Nắp hầm tầng dưới', category: 'Kiến trúc & Clutter', size: 1.12 },
    SM_Noah_ObsWindow: { label: 'Cửa sổ quan sát', category: 'Kiến trúc & Clutter', size: 1.60 },
    SM_St1_AirDuct: { label: 'Ống thông gió HVAC', category: 'Kiến trúc & Clutter', size: 2.60 },
    SM_Pipe_Run: { label: 'Đường ống công nghiệp', category: 'Kiến trúc & Clutter', size: 3.00 },
    SM_Wall_Conduit: { label: 'Ống dây điện nổi', category: 'Kiến trúc & Clutter', size: 1.65 },
    SM_Wall_BreakerBox: { label: 'Tủ cầu dao tổng', category: 'Kiến trúc & Clutter', size: 0.73 },
    SM_Wall_ExhaustFan: { label: 'Khung quạt hút tường', category: 'Kiến trúc & Clutter', size: 0.56 },
    SM_Wall_FanBlades: { label: 'Cánh quạt hút', category: 'Kiến trúc & Bút', size: 0.40 },
    SM_Wall_Clock: { label: 'Đồng hồ treo tường', category: 'Kiến trúc & Clutter', size: 0.48 },
    SM_Tube_Fixture: { label: 'Máng đèn huỳnh quang', category: 'Kiến trúc & Clutter', size: 1.84 },
    SM_Intercom_Speaker: { label: 'Loa thông báo quản đốc', category: 'Kiến trúc & Clutter', size: 0.36 },
    SM_Clutter_BenchTools: { label: 'Bộ đồ nghề vương vãi', category: 'Kiến trúc & Clutter', size: 0.28 },
    SM_Clutter_FloorCable: { label: 'Cáp điện cuộn trên sàn', category: 'Kiến trúc & Clutter', size: 1.65 },
    SM_Clutter_OilCan: { label: 'Bình dầu nhớt', category: 'Kiến trúc & Clutter', size: 0.16 },
    SM_Clutter_OilDrum: { label: 'Thùng phuy dầu', category: 'Kiến trúc & Clutter', size: 0.92 },
    SM_Clutter_RubberMat: { label: 'Thảm cao su chống trượt', category: 'Kiến trúc & Clutter', size: 1.35 },
    SM_St1_RubberMat: { label: 'Thảm cao su đục lỗ (Trạm 1)', category: 'Kiến trúc & Clutter', size: 1.38 },
    SM_Clutter_ShopMug: { label: 'Ca sắt uống nước', category: 'Kiến trúc & Clutter', size: 0.12 },
    SM_Clutter_WallVent: { label: 'Cửa thông gió tường', category: 'Kiến trúc & Clutter', size: 0.55 },
    SM_Clutter_WoodScrapCrate: { label: 'Thùng gỗ vụn', category: 'Kiến trúc & Clutter', size: 0.48 },
    SM_Clutter_WoodShavingsPatch: { label: 'Đống mạt cưa & phoi bào', category: 'Kiến trúc & Clutter', size: 0.42 },

    // Characters & Lore
    SM_Basement_Son: { label: 'Cậu thiếu niên (Rigged + Anim)', category: 'Nhân vật & Lore', size: 1.55 },
    Right_Arm: { label: 'Cánh tay FPS (Rigged)', category: 'Nhân vật & Lore', size: 0.65 },
    SM_WorkerGloveHand: { label: 'Bàn tay đeo găng', category: 'Nhân vật & Lore', size: 0.24 },
    SM_Tool_KnifeGloveHand: { label: 'Tay cầm dao gọt', category: 'Nhân vật & Lore', size: 0.26 },
    SM_Linh_Painting: { label: 'Bức tranh ký ức của Linh', category: 'Nhân vật & Lore', size: 1.24 },
    SM_Memory_Flower: { label: 'Bông hoa ký ức', category: 'Nhân vật & Lore', size: 0.34 },
    SM_Uniform_Folded: { label: 'Đồng phục công nhân gấp', category: 'Nhân vật & Lore', size: 0.34 },
    SM_IDCard_04: { label: 'Thẻ nhân viên #04', category: 'Nhân vật & Lore', size: 0.12 },
    SM_Lore_BurntPhotoNote: { label: 'Ảnh & ghi chú cháy xém', category: 'Nhân vật & Lore', size: 0.24 },
    SM_Lore_ClipboardNote: { label: 'Bảng kẹp giấy công thức', category: 'Nhân vật & Lore', size: 0.36 },
    SM_Lore_DossierFolder: { label: 'Hồ sơ #04 (Graphite)', category: 'Nhân vật & Lore', size: 0.28 },
    SM_Lore_OldInspectBook: { label: 'Sổ ghi chép cũ', category: 'Nhân vật & Lore', size: 0.34 },
    SM_Lore_TapeRecorder: { label: 'Máy ghi âm băng cối', category: 'Nhân vật & Lore', size: 0.30 }
};

function prettifyName(id) {
    return id
        .replace(/^SM_/, '')
        .replace(/^(Env|St1|St2|Lore|Clutter|Supply|Tool|Station\d*|Wall|Dorm|Archive|Part|Pencil)_/, '')
        .replace(/_/g, ' ')
        .trim();
}

function inferCategory(id, sourceGroup) {
    if (MODEL_META[id]?.category) return MODEL_META[id].category === 'Kiến trúc & Bút' ? 'Kiến trúc & Clutter' : MODEL_META[id].category;
    if (sourceGroup === 'pencil') return 'Dụng cụ & Bút chì';
    if (sourceGroup === 'cc0') return 'Đồ CC0 mở rộng';
    if (id.includes('Station')) return 'Trạm chế tác';
    if (id.includes('Supply')) return 'Vật tư & Thùng';
    if (id.includes('Tool') || id.includes('Pencil')) return 'Dụng cụ & Bút chì';
    if (id.includes('Lore')) return 'Nhân vật & Lore';
    return 'Kiến trúc & Clutter';
}

function inferSize(id, sourceGroup) {
    if (MODEL_META[id]?.size) return MODEL_META[id].size;
    if (sourceGroup === 'pencil') return 0.22;
    if (sourceGroup === 'cc0') return 0.65;
    return 0.60;
}

function countDocTris(doc) {
    let tris = 0;
    for (const mesh of doc.getRoot().listMeshes()) {
        for (const prim of mesh.listPrimitives()) {
            const idx = prim.getIndices();
            if (idx) {
                tris += Math.floor(idx.getCount() / 3);
            } else {
                const pos = prim.getAttribute('POSITION');
                if (pos) tris += Math.floor(pos.getCount() / 3);
            }
        }
    }
    return tris;
}

async function optimizeAndWriteGlb(io, ajs, srcPath, destRelPath, id) {
    const ext = path.extname(srcPath).toLowerCase();
    const rawBuf = fs.readFileSync(srcPath);
    let glbBuf = rawBuf;

    if (ext === '.fbx') {
        const fl = new ajs.FileList();
        fl.AddFile(path.basename(srcPath), rawBuf);
        const res = ajs.ConvertFileList(fl, 'glb2');
        if (!res.IsSuccess() || res.FileCount() === 0) {
            throw new Error(`AssimpJS failed on ${srcPath}: ${res.GetErrorCode()}`);
        }
        glbBuf = Buffer.from(res.GetFile(0).GetContent());
    }

    const doc = await io.readBinary(new Uint8Array(glbBuf));
    const hasSkin = doc.getRoot().listSkins().length > 0;
    const hasAnim = doc.getRoot().listAnimations().length > 0;
    const beforeTris = countDocTris(doc);

    const transforms = [];
    // Simplify ultra-dense static props (skip skinned meshes and light meshes <= 14k tris)
    if (!hasSkin && beforeTris > 14000) {
        const targetTris = HERO_1K_IDS.has(id) ? 14000 : 8500;
        const ratio = Math.max(0.06, Math.min(0.85, targetTris / beforeTris));
        transforms.push(
            weld({ tolerance: 0.0005 }),
            simplify({
                simplifier: MeshoptSimplifier,
                ratio,
                error: 0.015,
                lockBorder: true
            })
        );
    }

    const maxTex = HERO_1K_IDS.has(id) ? 768 : 512;
    if (doc.getRoot().listTextures().length > 0) {
        transforms.push(
            textureCompress({
                encoder: sharp,
                targetFormat: 'webp',
                resize: [maxTex, maxTex],
                quality: 80
            })
        );
    }

    transforms.push(dedup(), prune());
    await doc.transform(...transforms);

    const outPath = path.join(OUT_MODELS_DIR, destRelPath);
    fs.mkdirSync(path.dirname(outPath), { recursive: true });
    const outBytes = await io.writeBinary(doc);
    fs.writeFileSync(outPath, outBytes);

    return {
        rawBytes: rawBuf.length,
        optBytes: outBytes.byteLength,
        beforeTris,
        afterTris: countDocTris(doc),
        hasAnimations: hasAnim,
        hasSkin
    };
}

async function copyWorkshopTextures() {
    fs.mkdirSync(OUT_TEXTURES_DIR, { recursive: true });
    const texList = [
        { src: 'T_ConcreteFloor_Warm.png', out: 'concrete_floor.webp', size: 512 },
        { src: 'T_ConcreteWall_Warm.png', out: 'concrete_wall.webp', size: 512 },
        { src: 'T_ConcreteWall_Normal.png', out: 'concrete_wall_nrm.png', size: 512, png: true },
        { src: 'T_BenchWood_Base.png', out: 'bench_wood.webp', size: 512 },
        { src: 'T_BenchWood_Normal.png', out: 'bench_wood_nrm.png', size: 512, png: true },
        { src: 'T_CedarWood_Base.png', out: 'cedar_wood.webp', size: 512 },
        { src: 'T_BrushedSteel_Base.png', out: 'brushed_steel.webp', size: 512 },
        { src: 'T_HazardStripe.png', out: 'hazard_stripe.png', size: 128, png: true },
        { src: 'T_Decal_GraphiteGrime.png', out: 'decal_graphite.webp', size: 256 },
        { src: 'T_Decal_OilRust.png', out: 'decal_oil.webp', size: 256 },
        { src: 'T_LinhCanvas_Base.png', out: 'linh_canvas.webp', size: 512 },
        { src: 'T_QuotaBoard_Base.png', out: 'quota_board.webp', size: 512 }
    ];

    for (const item of texList) {
        const srcPath = path.join(SOURCE_ROOT, 'Art', 'Textures', item.src);
        if (!fs.existsSync(srcPath)) continue;
        const outPath = path.join(OUT_TEXTURES_DIR, item.out);
        let pipe = sharp(srcPath).resize(item.size, item.size, { fit: 'inside', withoutEnlargement: true });
        pipe = item.png ? pipe.png({ compressionLevel: 9 }) : pipe.webp({ quality: 82 });
        await pipe.toFile(outPath);
    }
}

async function main() {
    await MeshoptSimplifier.ready;
    const ajs = await assimpjs();
    const io = new NodeIO().registerExtensions(ALL_EXTENSIONS);

    fs.rmSync(OUT_MODELS_DIR, { recursive: true, force: true });
    fs.mkdirSync(OUT_MODELS_DIR, { recursive: true });

    const sources = [];
    const artDir = path.join(SOURCE_ROOT, 'Art', 'Models');
    for (const name of fs.readdirSync(artDir).sort()) {
        const full = path.join(artDir, name);
        if (!fs.statSync(full).isFile()) continue;
        const ext = path.extname(name).toLowerCase();
        if (ext !== '.glb' && ext !== '.fbx') continue;
        const id = path.basename(name, ext);
        sources.push({ id, srcPath: full, destRel: `art/${id}.glb`, sourceGroup: 'art' });
    }

    const resDir = path.join(SOURCE_ROOT, 'Resources', 'Art');
    for (const name of fs.readdirSync(resDir).sort()) {
        if (!name.toLowerCase().endsWith('.glb')) continue;
        const id = path.basename(name, '.glb');
        sources.push({ id, srcPath: path.join(resDir, name), destRel: `pencil/${id}.glb`, sourceGroup: 'pencil' });
    }

    const cc0Dir = path.join(SOURCE_ROOT, 'Models', 'CC0');
    for (const name of fs.readdirSync(cc0Dir).sort()) {
        if (!name.toLowerCase().endsWith('.glb')) continue;
        const id = path.basename(name, '.glb');
        sources.push({ id, srcPath: path.join(cc0Dir, name), destRel: `cc0/${id}.glb`, sourceGroup: 'cc0' });
    }

    const trellisCrank = path.join(SOURCE_ROOT, 'Models', 'Trellis', 'sharpener_crank.glb');
    if (fs.existsSync(trellisCrank)) {
        sources.push({ id: 'trellis_sharpener_crank', srcPath: trellisCrank, destRel: 'art/trellis_sharpener_crank.glb', sourceGroup: 'art' });
    }

    const manifest = [];
    let totalRaw = 0;
    let totalOpt = 0;

    for (let i = 0; i < sources.length; i++) {
        const s = sources[i];
        try {
            const stats = await optimizeAndWriteGlb(io, ajs, s.srcPath, s.destRel, s.id);
            totalRaw += stats.rawBytes;
            totalOpt += stats.optBytes;
            manifest.push({
                id: s.id,
                label: MODEL_META[s.id]?.label || prettifyName(s.id),
                category: inferCategory(s.id, s.sourceGroup),
                sourceGroup: s.sourceGroup,
                url: `/models/${s.destRel}`,
                defaultSize: inferSize(s.id, s.sourceGroup),
                tris: stats.afterTris,
                rawTris: stats.beforeTris,
                rawKB: Math.round(stats.rawBytes / 1024),
                optKB: Math.round(stats.optBytes / 1024),
                hasAnimations: stats.hasAnimations,
                hasSkin: stats.hasSkin
            });
            if ((i + 1) % 20 === 0 || i === sources.length - 1) {
                console.log(`[${i + 1}/${sources.length}] ${s.id}: ${Math.round(stats.rawBytes / 1024)}KB -> ${Math.round(stats.optBytes / 1024)}KB (${stats.beforeTris} -> ${stats.afterTris} tris)`);
            }
        } catch (err) {
            console.error(`[ERROR] ${s.id}:`, err.message);
        }
    }

    fs.writeFileSync(path.join(OUT_MODELS_DIR, 'manifest.json'), JSON.stringify(manifest, null, 2));
    await copyWorkshopTextures();

    const rawMB = (totalRaw / (1024 * 1024)).toFixed(2);
    const optMB = (totalOpt / (1024 * 1024)).toFixed(2);
    console.log(`\nDONE! Processed ${manifest.length}/${sources.length} models: ${rawMB} MB -> ${optMB} MB`);
}

main().catch((e) => {
    console.error(e);
    process.exit(1);
});

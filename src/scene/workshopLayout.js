// Coordinate mapping from Unity (PencilRoomBuilder.cs) to PlayCanvas (Right-handed Y-up):
//   PlayCanvas X = Unity X (West = -X, East = +X)
//   PlayCanvas Y = Unity Y (Up = +Y)
//   PlayCanvas Z = -Unity Z (North = -Z, South = +Z)

export const CAMERA_PRESETS = {
    overview: {
        label: 'Toàn xưởng',
        position: [-0.8, 10.5, 9.5],
        focus: [-0.5, 0.6, -0.4]
    },
    station1: {
        label: 'Trạm 1 (Ê-tô)',
        position: [-3.35, 2.15, -1.25],
        focus: [-3.35, 0.95, -3.55]
    },
    station2: {
        label: 'Trạm 2 & Lò nung',
        position: [1.55, 2.30, -1.05],
        focus: [1.65, 0.95, -3.62]
    },
    finishing: {
        label: 'Bàn hoàn thiện (3–6)',
        position: [-0.42, 2.35, 2.85],
        focus: [-0.42, 0.90, 5.45]
    },
    dorm: {
        label: 'Phòng nghỉ #07',
        position: [-6.8, 2.4, 2.2],
        focus: [-8.4, 0.85, 1.2]
    },
    archive: {
        label: 'Kho Archive',
        position: [6.5, 2.7, 0.6],
        focus: [7.0, 0.95, -1.5]
    }
};

export const WORKSHOP_BOXES = [
    // Floors
    { name: 'Floor_Dorm', pos: [-8.40, -0.25, 1.20], size: [4.2, 0.5, 4.2], mat: 'concreteDark', group: 'arch' },
    { name: 'Floor_MainUpper', pos: [-0.90, -0.25, -0.60], size: [11.2, 0.5, 7.8], mat: 'concreteFloor', group: 'arch' },
    { name: 'Floor_MainSouthBay', pos: [0.90, -0.25, 4.70], size: [7.6, 0.5, 3.2], mat: 'concreteFloor', group: 'arch' },
    { name: 'Floor_Archive', pos: [7.00, -0.25, -1.40], size: [5.0, 0.5, 4.2], mat: 'concreteDark', group: 'arch' },
    { name: 'Floor_StairsBase', pos: [7.60, -0.25, 1.60], size: [6.2, 0.5, 2.2], mat: 'concreteDark', group: 'arch' },

    // Ceiling & Steel I-Beams (toggled by Cutaway button)
    { name: 'Ceiling_Main', pos: [0.0, 2.70, 0.8], size: [21.6, 0.40, 11.4], mat: 'ceiling', group: 'ceiling' },
    { name: 'Ceiling_IBeam_Center', pos: [-1.82, 2.41, -0.60], size: [0.24, 0.18, 7.60], mat: 'beamSteel', group: 'ceiling' },
    { name: 'Ceiling_IBeam_West', pos: [-6.08, 2.41, -0.60], size: [0.22, 0.18, 7.60], mat: 'beamSteel', group: 'ceiling' },
    { name: 'Ceiling_IBeam_EastLong', pos: [1.95, 2.41, 0.90], size: [0.24, 0.18, 10.65], mat: 'beamSteel', group: 'ceiling' },
    { name: 'Ceiling_IBeam_CrossN', pos: [-0.90, 2.44, -0.60], size: [10.8, 0.12, 0.18], mat: 'beamSteel', group: 'ceiling' },
    { name: 'Ceiling_IBeam_CrossMidS', pos: [-0.90, 2.44, 3.15], size: [10.85, 0.12, 0.20], mat: 'beamSteel', group: 'ceiling' },
    { name: 'Ceiling_IBeam_CrossSouth', pos: [0.90, 2.44, 5.78], size: [7.35, 0.12, 0.18], mat: 'beamSteel', group: 'ceiling' },

    // Dorm #07 Walls (West Wing)
    { name: 'Wall_Dorm_West', pos: [-10.45, 1.25, 1.20], size: [0.32, 2.50, 4.3], mat: 'concreteWall', group: 'arch' },
    { name: 'Wall_Dorm_North', pos: [-8.40, 1.25, -0.85], size: [4.3, 2.50, 0.32], mat: 'concreteWall', group: 'arch' },
    { name: 'Wall_Dorm_South', pos: [-8.40, 1.25, 3.25], size: [4.3, 2.50, 0.32], mat: 'concreteWall', group: 'arch' },
    { name: 'Wall_Dorm_EastS', pos: [-6.40, 1.25, 2.6375], size: [0.28, 2.50, 1.225], mat: 'concreteWall', group: 'arch' },
    { name: 'Wall_Dorm_EastN', pos: [-6.40, 1.25, -1.6875], size: [0.28, 2.50, 5.525], mat: 'concreteWall', group: 'arch' },
    { name: 'Wall_Dorm_DoorLintel', pos: [-6.40, 2.275, 1.55], size: [0.28, 0.45, 0.99], mat: 'concreteWall', group: 'arch' },
    { name: 'Dorm_OpenDoorLeaf', pos: [-6.62, 1.025, 2.42], size: [0.95, 2.05, 0.06], rot: [0, -82, 0], mat: 'oak', group: 'arch' },
    { name: 'Dorm_DoorFrameL', pos: [-6.24, 1.025, 2.025], size: [0.06, 2.05, 0.06], mat: 'dormFrame', group: 'arch' },
    { name: 'Dorm_DoorFrameR', pos: [-6.24, 1.025, 1.075], size: [0.06, 2.05, 0.06], mat: 'dormFrame', group: 'arch' },
    { name: 'Dorm_DoorFrameTop', pos: [-6.24, 2.075, 1.55], size: [0.06, 0.06, 1.01], mat: 'dormFrame', group: 'arch' },

    // Main Hall Perimeter Walls
    { name: 'Wall_Main_North', pos: [-0.90, 1.25, -4.45], size: [11.3, 2.50, 0.32], mat: 'concreteWall', group: 'arch' },
    { name: 'Wall_Main_SouthWest', pos: [-4.60, 1.25, 3.25], size: [3.8, 2.50, 0.32], mat: 'concreteWall', group: 'arch' },
    { name: 'Wall_Delivery_West', pos: [-2.85, 1.25, 4.75], size: [0.32, 2.50, 3.2], mat: 'concreteWall', group: 'arch' },
    { name: 'Wall_Main_SouthFinish', pos: [0.90, 1.25, 6.25], size: [7.8, 2.50, 0.32], mat: 'concreteWall', group: 'arch' },

    // East Wall (Archive door + Delivery Hatch opening)
    { name: 'Wall_East_NorthSeg', pos: [4.60, 1.25, -2.9375], size: [0.30, 2.50, 3.025], mat: 'concreteWall', group: 'arch' },
    { name: 'Wall_East_ArchiveHeader', pos: [4.60, 2.275, -0.95], size: [0.30, 0.45, 0.98], mat: 'concreteWall', group: 'arch' },
    { name: 'Wall_East_NorthOfHatch', pos: [4.60, 1.25, 0.3525], size: [0.30, 2.50, 1.655], mat: 'concreteWall', group: 'arch' },
    { name: 'Wall_East_SouthOfHatch', pos: [4.60, 1.25, 4.085], size: [0.30, 2.50, 4.33], mat: 'concreteWall', group: 'arch' },
    { name: 'Wall_East_BelowHatch', pos: [4.60, 0.45, 1.55], size: [0.30, 0.90, 0.76], mat: 'concreteWall', group: 'arch' },
    { name: 'Wall_East_AboveHatch', pos: [4.60, 2.05, 1.55], size: [0.30, 0.90, 0.76], mat: 'concreteWall', group: 'arch' },
    { name: 'Archive_DoorFrameL', pos: [4.42, 1.025, -0.475], size: [0.06, 2.05, 0.06], mat: 'dormFrame', group: 'arch' },
    { name: 'Archive_DoorFrameR', pos: [4.42, 1.025, -1.425], size: [0.06, 2.05, 0.06], mat: 'dormFrame', group: 'arch' },
    { name: 'Archive_DoorFrameTop', pos: [4.42, 2.06, -0.95], size: [0.06, 0.06, 1.01], mat: 'dormFrame', group: 'arch' },
    { name: 'Archive_DoorLockLED', pos: [4.40, 2.13, -0.95], size: [0.03, 0.03, 0.08], mat: 'redGlow', group: 'arch' },

    // Archive Outer Walls
    { name: 'Wall_Archive_North', pos: [7.00, 1.25, -3.45], size: [5.0, 2.50, 0.32], mat: 'concreteWall', group: 'arch' },
    { name: 'Wall_Archive_East', pos: [9.45, 1.25, -1.40], size: [0.32, 2.50, 4.3], mat: 'concreteWall', group: 'arch' },
    { name: 'Wall_Archive_SouthL', pos: [4.8375, 1.25, 0.60], size: [0.475, 2.50, 0.28], mat: 'concreteWall', group: 'arch' },
    { name: 'Wall_Archive_SouthR', pos: [7.7375, 1.25, 0.60], size: [3.425, 2.50, 0.28], mat: 'concreteWall', group: 'arch' },
    { name: 'Wall_Archive_StairsHeader', pos: [5.55, 2.275, 0.60], size: [0.98, 0.45, 0.28], mat: 'concreteWall', group: 'arch' },

    // Stairwell Up To Mansion
    { name: 'Stairwell_WallS', pos: [7.60, 1.25, 2.60], size: [6.2, 2.50, 0.32], mat: 'concreteWall', group: 'arch' },
    { name: 'Stairwell_WallE', pos: [10.65, 1.65, 1.60], size: [0.32, 3.30, 2.3], mat: 'concreteWall', group: 'arch' },
    { name: 'Stairwell_Handrail', pos: [8.15, 1.85, 0.82], size: [4.0, 0.06, 0.06], mat: 'steel', group: 'arch' },

    // Concrete Baseboards
    { name: 'Baseboard_SouthFinish', pos: [0.88, 0.08, 6.06], size: [7.45, 0.16, 0.06], mat: 'baseboard', group: 'arch' },
    { name: 'Baseboard_SouthWest', pos: [-4.58, 0.08, 3.06], size: [3.60, 0.16, 0.06], mat: 'baseboard', group: 'arch' },
    { name: 'Baseboard_DelivWest', pos: [-2.66, 0.08, 4.68], size: [0.06, 0.16, 3.10], mat: 'baseboard', group: 'arch' },
    { name: 'Baseboard_EastSouth', pos: [4.42, 0.08, 4.10], size: [0.06, 0.16, 4.10], mat: 'baseboard', group: 'arch' },
    { name: 'Baseboard_WestNorth', pos: [-6.23, 0.08, -1.65], size: [0.06, 0.16, 5.20], mat: 'baseboard', group: 'arch' },
    { name: 'Baseboard_DormNorth', pos: [-8.40, 0.08, -0.66], size: [3.90, 0.16, 0.06], mat: 'baseboard', group: 'arch' },
    { name: 'Baseboard_DormSouth', pos: [-8.40, 0.08, 3.06], size: [3.90, 0.16, 0.06], mat: 'baseboard', group: 'arch' },

    // Yellow Safety Lines & Hazard Framing
    { name: 'SafetyLine_LeftFG_N', pos: [-4.65, 0.005, -1.62], size: [2.90, 0.006, 0.062], mat: 'yellowLine', group: 'arch' },
    { name: 'SafetyLine_LeftFG_E', pos: [-3.20, 0.005, -0.92], size: [0.062, 0.006, 1.46], mat: 'yellowLine', group: 'arch' },
    { name: 'SafetyLine_Station2_S', pos: [1.52, 0.005, -2.02], size: [5.65, 0.006, 0.062], mat: 'yellowLine', group: 'arch' },
    { name: 'SafetyLine_Station2_W', pos: [-0.12, 0.005, -3.12], size: [0.062, 0.006, 2.24], mat: 'yellowLine', group: 'arch' },
    { name: 'SafetyLine_SEBay_W', pos: [2.48, 0.005, 4.18], size: [0.062, 0.006, 3.65], mat: 'yellowLine', group: 'arch' },
    { name: 'SafetyLine_SEBay_N', pos: [3.44, 0.005, 2.35], size: [1.96, 0.006, 0.062], mat: 'yellowLine', group: 'arch' },
    { name: 'SafetyLine_Delivery_W', pos: [3.08, 0.005, 1.55], size: [0.062, 0.006, 1.32], mat: 'yellowLine', group: 'arch' },
    { name: 'SafetyLine_Delivery_N', pos: [3.74, 0.005, 0.90], size: [1.36, 0.006, 0.062], mat: 'yellowLine', group: 'arch' },
    { name: 'SafetyLine_SWZone_N', pos: [-4.55, 0.005, 2.32], size: [3.30, 0.006, 0.062], mat: 'yellowLine', group: 'arch' },

    // Hazard Stripe Zone around Finishing Line (Stations 3-6)
    { name: 'HazardZone_N', pos: [-0.42, 0.006, 3.525], size: [4.65, 0.006, 0.11], mat: 'hazard', group: 'arch' },
    { name: 'HazardZone_S', pos: [-0.42, 0.006, 5.775], size: [4.65, 0.006, 0.11], mat: 'hazard', group: 'arch' },
    { name: 'HazardZone_W', pos: [-2.745, 0.006, 4.65], size: [0.11, 0.006, 2.25], mat: 'hazard', group: 'arch' },
    { name: 'HazardZone_E', pos: [1.905, 0.006, 4.65], size: [0.11, 0.006, 2.25], mat: 'hazard', group: 'arch' },

    // Bunk Bed Frame & Dorm Stool & Trunk (from PencilRoomBuilder)
    { name: 'Bunk_LowerFrame', pos: [-9.55, 0.36, 1.20], size: [1.06, 0.08, 2.06], mat: 'steel', group: 'arch' },
    { name: 'Bunk_LowerMattress', pos: [-9.55, 0.48, 1.20], size: [0.98, 0.16, 1.96], mat: 'bedFabric', group: 'arch' },
    { name: 'Bunk_LowerPillow', pos: [-9.55, 0.60, 0.48], size: [0.68, 0.11, 0.36], mat: 'paper', group: 'arch' },
    { name: 'Bunk_UpperFrame', pos: [-9.55, 1.38, 1.20], size: [1.06, 0.08, 2.06], mat: 'steel', group: 'arch' },
    { name: 'Bunk_UpperMattress', pos: [-9.55, 1.50, 1.20], size: [0.98, 0.16, 1.96], mat: 'bedFabric', group: 'arch' },
    { name: 'Bunk_UpperPillow', pos: [-9.55, 1.62, 0.48], size: [0.68, 0.11, 0.36], mat: 'paper', group: 'arch' },
    { name: 'Dorm_MilitaryTrunk', pos: [-7.45, 0.28, 2.65], size: [1.18, 0.56, 0.54], mat: 'militaryGreen', group: 'arch' },
    { name: 'Dorm_StoolTop', pos: [-7.20, 0.48, -0.15], size: [0.42, 0.06, 0.42], mat: 'oak', group: 'arch' },

    // Archive 3-tier Emotion Shelf + Emotion Boxes #01-#06 + Desk Monitor
    { name: 'Archive_ShelfTier1', pos: [7.20, 0.14, -2.92], size: [2.96, 0.04, 0.56], mat: 'steel', group: 'arch' },
    { name: 'Archive_ShelfTier2', pos: [7.20, 0.82, -2.92], size: [2.96, 0.04, 0.56], mat: 'steel', group: 'arch' },
    { name: 'Archive_ShelfTier3', pos: [7.20, 1.48, -2.92], size: [2.96, 0.04, 0.56], mat: 'steel', group: 'arch' },
    { name: 'Archive_EmotionBox01', pos: [6.20, 1.66, -2.90], size: [0.38, 0.30, 0.32], mat: 'cardboard', group: 'arch' },
    { name: 'Archive_EmotionBox02', pos: [6.90, 1.66, -2.90], size: [0.38, 0.30, 0.32], mat: 'cardboard', group: 'arch' },
    { name: 'Archive_EmotionBox03', pos: [7.60, 1.66, -2.90], size: [0.38, 0.30, 0.32], mat: 'cardboard', group: 'arch' },
    { name: 'Archive_EmotionBox04', pos: [6.20, 1.00, -2.90], size: [0.38, 0.30, 0.32], mat: 'cardboard', group: 'arch' },
    { name: 'Archive_EmotionBox05', pos: [6.90, 1.00, -2.90], size: [0.38, 0.30, 0.32], mat: 'cardboard', group: 'arch' },
    { name: 'Archive_EmotionBox06', pos: [7.60, 1.00, -2.90], size: [0.38, 0.30, 0.32], rot: [0, -9, 0], mat: 'cardboard', group: 'arch' },
    { name: 'Archive_MonitorBezel', pos: [7.10, 1.065, 0.24], size: [0.52, 0.32, 0.05], mat: 'darkSteel', group: 'arch' },
    { name: 'Archive_MonitorScreen', pos: [7.10, 1.065, 0.214], size: [0.47, 0.27, 0.006], mat: 'screenGlow', group: 'arch' },
    { name: 'Archive_TallCabinetE', pos: [8.80, 0.78, -0.25], size: [0.62, 1.56, 0.72], mat: 'darkSteel', group: 'arch' }
];

// Add 12 Stair steps & 4 bunk corner posts procedurally in workshopScene.js
export const WORKSHOP_LIGHTS = [
    { name: 'Light_Station1_Pendant', type: 'spot', pos: [-3.35, 2.18, -3.55], rot: [-90, 0, 0], color: [1.0, 0.84, 0.56], intensity: 3.6, range: 6.5, outerCone: 52, innerCone: 26, shadows: true },
    { name: 'Light_Station2_Pendant', type: 'spot', pos: [0.92, 2.18, -3.60], rot: [-90, 0, 0], color: [1.0, 0.85, 0.60], intensity: 3.4, range: 6.5, outerCone: 50, innerCone: 24, shadows: true },
    { name: 'Light_Furnace_FireGlow', type: 'omni', pos: [2.64, 0.96, -3.35], color: [1.0, 0.46, 0.14], intensity: 2.2, range: 4.2, shadows: false },
    { name: 'Light_Finish_Table1', type: 'spot', pos: [-1.55, 2.02, 5.75], rot: [-68, 180, 0], color: [1.0, 0.74, 0.40], intensity: 2.8, range: 5.0, outerCone: 45, innerCone: 22, shadows: false },
    { name: 'Light_Finish_Table2', type: 'spot', pos: [0.72, 2.02, 5.75], rot: [-68, 180, 0], color: [1.0, 0.74, 0.40], intensity: 2.8, range: 5.0, outerCone: 45, innerCone: 22, shadows: false },
    { name: 'Light_Dorm_Warm', type: 'omni', pos: [-8.40, 2.15, 1.20], color: [1.0, 0.74, 0.40], intensity: 2.1, range: 7.0, shadows: false },
    { name: 'Light_Archive_Cyan', type: 'omni', pos: [7.00, 2.10, -1.40], color: [0.55, 0.82, 0.86], intensity: 2.1, range: 7.5, shadows: false },
    { name: 'Light_Center_Fluorescent', type: 'omni', pos: [-0.80, 2.22, 0.60], color: [0.92, 0.92, 0.85], intensity: 1.9, range: 11.0, shadows: false },
    { name: 'Light_Delivery_Accent', type: 'omni', pos: [3.55, 2.15, 1.55], color: [0.96, 0.72, 0.42], intensity: 1.8, range: 6.2, shadows: false }
];

// Default Workshop props placed accurately from PencilRoomBuilder.cs (all editable/movable!)
export const WORKSHOP_DEFAULT_PROPS = [
    // Pillars (Concrete)
    { id: 'SM_Concrete_Pillar', name: 'Cột góc Tây-Bắc', pos: [-6.08, 0, -4.10], rot: [0, 0, 0], exactSize: [0.36, 2.50, 0.36] },
    { id: 'SM_Concrete_Pillar', name: 'Cột giữa cầu nối', pos: [-1.82, 0, -4.10], rot: [0, 0, 0], exactSize: [0.38, 2.50, 0.38] },
    { id: 'SM_Concrete_Pillar', name: 'Cột tường Đông Bắc', pos: [4.36, 0, -4.16], rot: [0, 0, 0], exactSize: [0.34, 2.50, 0.34] },
    { id: 'SM_Concrete_Pillar', name: 'Cột giữa tường Nam', pos: [-0.42, 0, 6.02], rot: [0, 0, 0], exactSize: [0.34, 2.50, 0.34] },

    // Station 1: Woodworking Zone (West-North)
    { id: 'SM_Env_WorkshopTable', name: 'Bàn thợ Trạm 1', pos: [-3.35, 0, -3.55], rot: [0, 0, 0], exactSize: [2.20, 0.80, 1.15] },
    { id: 'SM_Station1_BenchVise', name: 'Ê-tô kẹp gỗ (Trạm 1)', pos: [-4.08, 0.80, -3.38], rot: [0, 90, 0], targetSize: 0.48 },
    { id: 'SM_Tool_WoodcarvingGouge', name: 'Dao đục rãnh (Trạm 1)', pos: [-3.65, 0.80, -3.28], rot: [0, -25, 0], targetSize: 0.28 },
    { id: 'SM_St1_ChiselSet', name: 'Bộ đục gỗ (Trạm 1)', pos: [-3.20, 0.80, -3.55], rot: [0, 45, 0], targetSize: 0.30 },
    { id: 'SM_St1_DeskLamp', name: 'Đèn bàn Trạm 1', pos: [-3.84, 0.80, -3.84], rot: [0, 38, 0], targetSize: 0.72 },
    { id: 'SM_St1_ToolPegboard', name: 'Bảng dụng cụ Trạm 1', pos: [-3.35, 1.18, -4.24], rot: [0, 0, 0], targetSize: 1.12 },
    { id: 'SM_St1_RubberMat', name: 'Thảm cao su Trạm 1', pos: [-3.35, 0.002, -2.68], rot: [0, 0, 0], targetSize: 1.38 },
    { id: 'SM_Wall_ExhaustFan', name: 'Quạt hút tường Bắc', pos: [-5.25, 1.66, -4.24], rot: [0, 0, 0], targetSize: 0.56 },
    { id: 'SM_St1_WoodPallet', name: 'Pallet gỗ nguyên liệu', pos: [-5.48, 0, -2.78], rot: [0, 90, 0], targetSize: 1.08 },
    { id: 'SM_St1_SlattedCrate', name: 'Thùng gỗ nan Trạm 1', pos: [-5.48, 0.14, -2.78], rot: [0, 0, 0], targetSize: 0.72 },
    { id: 'SM_St1_CornerCrate', name: 'Thùng gỗ góc A', pos: [-5.60, 0, -3.86], rot: [0, 4, 0], targetSize: 0.78 },
    { id: 'SM_St1_CornerCrate', name: 'Thùng gỗ góc C', pos: [-4.88, 0, -3.76], rot: [0, -6, 0], targetSize: 0.76 },
    { id: 'SM_St1_CornerCrate', name: 'Thùng gỗ góc B (trên)', pos: [-5.52, 0.56, -3.84], rot: [0, 8, 0], targetSize: 0.74 },
    { id: 'SM_St1_WoodPlank', name: 'Thanh gỗ Cedar 1', pos: [-2.62, 0.80, -3.68], rot: [0, 5, 90], targetSize: 0.24 },
    { id: 'SM_St1_WoodPlank', name: 'Thanh gỗ Cedar 2', pos: [-2.60, 0.835, -3.66], rot: [0, -10, 90], targetSize: 0.22 },
    { id: 'SM_St1_ToolboxChest', name: 'Hòm đồ nghề kệ dưới', pos: [-2.93, 0.23, -3.55], rot: [0, 0, 0], targetSize: 0.44 },
    { id: 'SM_Clutter_WoodShavingsPatch', name: 'Mạt cưa trên sàn Trạm 1', pos: [-3.28, 0.015, -2.66], rot: [0, 32, 0], targetSize: 0.44 },

    // Center Bridge (Supplies: Graphite, Clay, Water)
    { id: 'SM_Supply_GraphiteBarrel', name: 'Phuy bột than chì', pos: [-1.34, 0, -3.78], rot: [0, 0, 0], targetSize: 0.88, heightOnly: true },
    { id: 'SM_Tool_PowderScoop', name: 'Xẻng xúc bột chì', pos: [-1.28, 0.78, -3.72], rot: [14, 35, -8], targetSize: 0.32 },
    { id: 'SM_St2_BurlapSack', name: 'Bao tải bố A', pos: [-1.58, 0, -3.16], rot: [84, 18, -8], exactSize: [0.42, 0.62, 0.38] },
    { id: 'SM_St2_BurlapSack', name: 'Bao tải bố B', pos: [-1.18, 0, -3.12], rot: [82, -20, 6], exactSize: [0.44, 0.66, 0.40] },
    { id: 'SM_Wood_Pallet', name: 'Pallet nguyên liệu cầu nối', pos: [-0.56, 0, -3.52], rot: [0, 0, 0], exactSize: [0.86, 0.13, 0.78] },
    { id: 'SM_Supply_WaterJerrycan', name: 'Can nước xanh (Cầu nối)', pos: [-0.72, 0.13, -3.34], rot: [0, -22, 0], targetSize: 0.42, heightOnly: true },
    { id: 'SM_Supply_ClayBucket', name: 'Xô đất sét ướt', pos: [-0.36, 0.13, -3.66], rot: [0, 22, 0], targetSize: 0.48, heightOnly: true },
    { id: 'SM_Lore_ClipboardNote', name: 'Bảng kẹp công thức', pos: [-0.76, 1.46, -4.24], rot: [90, 0, 0], targetSize: 0.36 },

    // Station 2: Mix, Extrude & Brick Furnace
    { id: 'SM_Env_WorkshopBench', name: 'Bàn inox Trạm 2', pos: [0.92, 0, -3.64], rot: [0, 0, 0], exactSize: [1.74, 0.80, 0.88] },
    { id: 'SM_Station2_Mortar', name: 'Cối trộn bột chì', pos: [0.70, 0.80, -3.66], rot: [0, 0, 0], targetSize: 0.22 },
    { id: 'SM_Tool_MortarPestle', name: 'Chày giã bột', pos: [0.70, 0.89, -3.66], rot: [0, 0, 0], targetSize: 0.17 },
    { id: 'SM_Station2_LeadExtruder', name: 'Máy đùn lõi chì', pos: [1.10, 0.80, -3.72], rot: [0, 90, 0], targetSize: 0.36, heightOnly: true },
    { id: 'SM_St2_LeadBakingTray', name: 'Khay nung lõi chì', pos: [1.54, 0.80, -3.72], rot: [0, 0, 0], targetSize: 0.38 },
    { id: 'SM_St2_FurnaceTongsGloves', name: 'Kìm rèn & găng tay lò', pos: [1.56, 0.80, -3.40], rot: [0, 15, 0], targetSize: 0.48 },
    { id: 'SM_St1_RubberMat', name: 'Thảm cao su Trạm 2', pos: [0.92, 0.002, -2.68], rot: [0, 0, 0], targetSize: 1.44 },
    { id: 'SM_Env_Furnace', name: 'Lò nung gạch công nghiệp', pos: [2.64, 0, -3.60], rot: [0, 0, 0], targetSize: 1.70, heightOnly: true },
    { id: 'SM_Furnace_TempGauge', name: 'Đồng hồ nhiệt độ lò', pos: [2.64, 1.38, -2.98], rot: [0, 0, 0], targetSize: 0.26, heightOnly: true },
    { id: 'kiln_chimney', name: 'Ống khói lò nung', pos: [2.64, 1.65, -3.64], rot: [0, 0, 0], exactSize: [0.28, 0.78, 0.28] },
    { id: 'SM_Env_WoodLogStack', name: 'Củi đốt lò nung', pos: [2.64, 0, -3.28], rot: [0, 90, 0], targetSize: 0.46 },
    { id: 'SM_St1_ToolboxChest', name: 'Hòm đồ cạnh lò nung', pos: [3.54, 0, -3.44], rot: [0, -14, 0], targetSize: 0.36 },
    { id: 'SM_Supply_WaterBucket', name: 'Xô nước kệ dưới Trạm 2', pos: [1.04, 0.24, -3.68], rot: [0, 18, 0], targetSize: 0.30 },

    // Finishing Line (South Bay: Stations 3, 4, 5, 6 + Ferrule)
    { id: 'SM_Env_WorkshopTable', name: 'Bàn hoàn thiện 1 (Trạm 3–4)', pos: [-1.55, 0, 5.45], rot: [0, 180, 0], exactSize: [2.15, 0.80, 1.18] },
    { id: 'SM_Env_WorkshopTable', name: 'Bàn hoàn thiện 2 (Trạm 5–6)', pos: [0.72, 0, 5.45], rot: [0, 180, 0], exactSize: [2.15, 0.80, 1.18] },
    { id: 'SM_Workbench_Lamp', name: 'Đèn bàn hoàn thiện 1', pos: [-1.55, 0.80, 5.96], rot: [0, 180, 0], targetSize: 0.56 },
    { id: 'SM_Workbench_Lamp', name: 'Đèn bàn hoàn thiện 2', pos: [0.72, 0.80, 5.96], rot: [0, 180, 0], targetSize: 0.56 },
    { id: 'SM_Station3_GluePress', name: 'Máy ép keo thủy lực (Trạm 3)', pos: [-2.05, 0.80, 5.45], rot: [0, 180, 0], targetSize: 0.41, heightOnly: true },
    { id: 'SM_Tool_GlueBottle', name: 'Lọ keo thủy tinh (Trạm 3)', pos: [-1.75, 0.80, 5.35], rot: [0, 15, 0], targetSize: 0.145, heightOnly: true },
    { id: 'SM_Station4_SandingMachine', name: 'Máy tiện tròn bút (Trạm 4)', pos: [-1.02, 0.80, 5.33], rot: [0, 90, 0], targetSize: 0.60 },
    { id: 'SM_Station_PaintTray', name: 'Khay sơn màu (Trạm 5)', pos: [0.35, 0.80, 5.45], rot: [0, 72, 0], targetSize: 0.46 },
    { id: 'SM_Tool_PaintCan', name: 'Hũ sơn Vàng', pos: [0.22, 0.808, 5.40], rot: [0, 18, 0], targetSize: 0.12, heightOnly: true },
    { id: 'SM_Tool_PaintCan', name: 'Hũ sơn Đỏ', pos: [0.22, 0.808, 5.52], rot: [0, 105, 0], targetSize: 0.12, heightOnly: true },
    { id: 'SM_Tool_PaintBrush', name: 'Cọ sơn (Trạm 5)', pos: [0.02, 0.83, 5.42], rot: [0, 12, -82], targetSize: 0.18 },
    { id: 'SM_Station6_PencilSharpener', name: 'Máy gọt bút (Trạm 6)', pos: [1.18, 0.80, 5.42], rot: [0, 90, 0], targetSize: 0.22, heightOnly: true },
    { id: 'SM_Inspect_Lamp', name: 'Đèn soi kiểm tra (Trạm 6)', pos: [0.85, 0.80, 5.10], rot: [0, 50, 0], targetSize: 0.44 },
    { id: 'SM_Inspect_Loupe', name: 'Kính lúp soi bút', pos: [1.55, 0.80, 5.15], rot: [0, -24, 0], targetSize: 0.25 },
    { id: 'SM_Wood_Pallet', name: 'Pallet Tẩy & Vòng đồng', pos: [2.50, 0, 5.45], rot: [0, 0, 0], targetSize: 1.18 },
    { id: 'SM_Supply_WoodenCrate', name: 'Thùng gỗ Tẩy & Vòng đồng', pos: [2.50, 0.14, 5.45], rot: [0, 0, 0], targetSize: 0.85 },

    // Side Zones, Delivery Hatch, Dorm & Archive Props
    { id: 'SM_Station7_ServiceHatch', name: 'Cửa giao hàng (Trạm 7)', pos: [4.42, 0.96, 1.55], rot: [0, -90, 0], targetSize: 1.15 },
    { id: 'SM_Door_Corridor', name: 'Cửa Kho Lưu Trữ (Khóa)', pos: [4.56, 0, -0.95], rot: [0, -90, 0], exactSize: [0.95, 2.05, 0.14] },
    { id: 'SM_Door_Corridor', name: 'Cửa cầu thang lên nhà', pos: [5.55, 0, 0.58], rot: [0, 180, 0], exactSize: [0.95, 2.05, 0.14] },
    { id: 'SM_Scrap_Bin', name: 'Thùng phế liệu', pos: [-3.35, 0, 2.75], rot: [0, -155, 0], targetSize: 0.72 },
    { id: 'SM_Wall_BreakerBox', name: 'Tủ cầu dao tổng', pos: [-6.12, 0.85, -0.45], rot: [0, 90, 0], targetSize: 0.73 },
    { id: 'SM_Quota_Board', name: 'Bảng Quota xưởng', pos: [-4.55, 1.05, 3.05], rot: [0, 90, 0], targetSize: 1.25 },
    { id: 'SM_Linh_Painting', name: 'Bức tranh ký ức Linh', pos: [-7.92, 0.65, -0.65], rot: [0, 0, 0], targetSize: 1.24 },
    { id: 'SM_Memory_Flower', name: 'Bông hoa ký ức', pos: [-7.65, 0, -0.40], rot: [0, 0, 0], targetSize: 0.34 },
    { id: 'SM_Uniform_Folded', name: 'Đồng phục công nhân gấp', pos: [-7.45, 0.56, 2.65], rot: [0, 90, 0], targetSize: 0.34 },
    { id: 'SM_IDCard_04', name: 'Thẻ nhân viên #04', pos: [-7.20, 0.51, -0.15], rot: [0, 22, 0], targetSize: 0.12 },
    { id: 'SM_Intercom_Speaker', name: 'Loa thông báo (Phòng #07)', pos: [-8.20, 1.85, -0.62], rot: [0, 0, 0], targetSize: 0.36 },
    { id: 'SM_Archive_RustDrawer', name: 'Ngăn kéo tem đỏ (Archive)', pos: [5.25, 0, -2.15], rot: [0, 90, 0], targetSize: 1.15 },
    { id: 'SM_Box07_Sealed', name: 'Hộp #07 niêm phong', pos: [5.30, 0, -2.75], rot: [0, 180, 0], targetSize: 0.85 },
    { id: 'SM_Env_WorkshopTable', name: 'Bàn làm việc Archive', pos: [7.10, 0, 0.02], rot: [0, 180, 0], exactSize: [1.45, 0.80, 0.85] },
    { id: 'SM_Chair_Industrial', name: 'Ghế sắt Archive', pos: [7.10, 0, -0.85], rot: [0, 0, 0], targetSize: 0.82 },
    { id: 'SM_Noah_ObsWindow', name: 'Cửa sổ quan sát Archive', pos: [9.26, 0.90, -1.40], rot: [0, -90, 0], targetSize: 1.60 },
    { id: 'SM_Wall_PosterBoard', name: 'Bảng ghim Archive', pos: [9.26, 1.20, -1.65], rot: [0, -90, 0], targetSize: 1.15 },
    { id: 'SM_Lore_TapeRecorder', name: 'Máy ghi âm (Archive)', pos: [7.10, 0.80, -0.20], rot: [0, 15, 0], targetSize: 0.30 },
    { id: 'SM_Lore_DossierFolder', name: 'Hồ sơ #04 (Archive)', pos: [5.25, 0.85, -2.15], rot: [0, 0, 0], targetSize: 0.28 },

    // Side & Foreground Clutter + Overhead HVAC Ducts
    { id: 'SM_Supply_WaterBucket', name: 'Xô nước góc Tây', pos: [-5.88, 0, -1.55], rot: [0, 24, 0], targetSize: 0.38 },
    { id: 'SM_Supply_WoodCrate', name: 'Thùng gỗ tiền cảnh trái', pos: [-5.30, 0, -0.92], rot: [0, 8, 0], exactSize: [0.82, 0.60, 0.64] },
    { id: 'SM_St1_ToolboxChest', name: 'Hòm đồ nghề A (tiền cảnh)', pos: [-4.56, 0, -0.76], rot: [0, 16, 0], targetSize: 0.46 },
    { id: 'SM_Clutter_FloorCable', name: 'Cáp điện trên sàn', pos: [-4.68, 0, -1.38], rot: [0, 12, 0], targetSize: 1.65 },
    { id: 'SM_Clutter_OilDrum', name: 'Thùng phuy dầu góc Đông', pos: [3.98, 0, -3.85], rot: [0, -20, 0], targetSize: 0.92, heightOnly: true },
    { id: 'SM_Supply_WoodCrate', name: 'Thùng gỗ tường Đông', pos: [4.02, 0, -3.02], rot: [0, 90, 0], exactSize: [0.56, 0.50, 0.72] },
    { id: 'SM_Supply_WaterJerrycan', name: 'Can nhựa trên thùng Đông', pos: [4.02, 0.50, -3.02], rot: [0, -72, 0], targetSize: 0.40, heightOnly: true },
    { id: 'SM_Tool_Cart', name: 'Xe đẩy dụng cụ', pos: [3.60, 0, -2.15], rot: [0, -112, 0], targetSize: 0.88 },
    { id: 'SM_Clutter_ShopMug', name: 'Ca sắt trên bàn 2', pos: [0.72, 0.80, 5.80], rot: [0, -22, 0], targetSize: 0.11, heightOnly: true },
    { id: 'SM_Clutter_OilCan', name: 'Bình dầu trên bàn 1', pos: [-1.55, 0.80, 5.80], rot: [0, 128, 0], targetSize: 0.14, heightOnly: true }
];

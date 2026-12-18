# สร้างชาวบ้าน 6 คน (ชาย 3 หญิง 3) สไตล์บล็อกเดียวกับ NPC พ่อค้า + ท่า Idle / Walk / Wave
# รัน:  blender -b --python Blender/make_villagers.py
# ผลลัพธ์: Blender/CozyHook_Villagers.blend และ Assets/Resources/Villagers/Villager_*.fbx
import bpy, bmesh, math, os
from mathutils import Matrix, Quaternion, Vector

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT_FBX = os.path.join(ROOT, "Assets", "Resources", "Villagers")
OUT_BLEND = os.path.join(ROOT, "Blender", "CozyHook_Villagers.blend")
os.makedirs(OUT_FBX, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.render.fps = 30

# ---------------------------------------------------------------- helpers
class Char:
    def __init__(self, name, height=1.0, shoulder=0.273, torso_w=0.207, hip_w=0.103):
        self.name, self.h, self.sx, self.tw, self.hw = name, height, shoulder, torso_w, hip_w
        self.boxes, self.mats = [], {}

    def mat(self, key, rgb):
        self.mats[key] = rgb
        return key

    def box(self, bone, x0, x1, y0, y1, z0, z1, mat):
        self.boxes.append((bone, (x0, y0, z0), (x1, y1, z1), mat))

    def pair(self, bone, x0, x1, y0, y1, z0, z1, mat):
        """กล่องคู่ซ้าย/ขวา (ให้พิกัดฝั่งซ้าย x บวก)"""
        sided = bone in ("Thigh", "Shin", "UpperArm", "Forearm", "Hand")
        self.box(bone + ".L" if sided else bone, x0, x1, y0, y1, z0, z1, mat)
        self.box(bone + ".R" if sided else bone, -x1, -x0, y0, y1, z0, z1, mat)


def body(c, skin, shirt, pants, shoes, long_sleeve=True, shorts=False, bare_thigh=False):
    s, tw, hw = c.sx, c.tw, c.hw
    a = s - 0.273                                   # เลื่อนแขนตามความกว้างไหล่
    # ขา
    c.pair("Thigh", hw - 0.079, hw + 0.08, -0.085, 0.085, 0.461, 0.837, skin if bare_thigh else pants)
    c.pair("Shin", hw - 0.075, hw + 0.076, -0.08, 0.08, 0.094, 0.462, skin if (shorts or bare_thigh) else pants)
    if shorts:
        c.pair("Thigh", hw - 0.083, hw + 0.084, -0.089, 0.089, 0.62, 0.84, pants)
        c.pair("Thigh", hw - 0.079, hw + 0.08, -0.085, 0.085, 0.461, 0.62, skin)
    c.pair("Shin", hw - 0.079, hw + 0.08, -0.16, 0.094, 0.0, 0.103, shoes)
    # แขน
    c.pair("UpperArm", 0.207 + a, 0.338 + a, -0.075, 0.075, 1.104, 1.358, shirt)
    c.pair("Forearm", 0.214 + a, 0.331 + a, -0.068, 0.068, 0.888, 1.123, shirt if long_sleeve else skin)
    c.pair("Hand", 0.221 + a, 0.324 + a, -0.056, 0.056, 0.79, 0.902, skin)
    # ลำตัว คอ หัว
    c.box("Hips", -tw, tw, -0.113, 0.113, 0.78, 0.912, pants)
    c.box("Spine", -tw, tw, -0.122, 0.122, 0.893, 1.363, shirt)
    c.box("Spine", -0.071, 0.071, -0.071, 0.071, 1.354, 1.41, skin)
    c.box("Head", -0.169, 0.169, -0.16, 0.16, 1.401, 1.739, skin)
    # หน้า
    eyes = c.mat("Eyes", (0.06, 0.05, 0.05))
    shine = c.mat("EyeShine", (1, 1, 1))
    c.pair("Head", 0.056, 0.103, -0.171, -0.152, 1.567, 1.629, eyes)
    c.box("Head", 0.083, 0.096, -0.177, -0.167, 1.606, 1.619, shine)
    c.box("Head", -0.077, -0.064, -0.177, -0.167, 1.606, 1.619, shine)
    c.box("Head", -0.028, 0.028, -0.204, -0.157, 1.518, 1.574, skin)
    c.box("Head", -0.033, 0.033, -0.172, -0.157, 1.495, 1.513, c.mat("Mouth", (0.45, 0.15, 0.15)))


def cheeks(c, rgb=(0.95, 0.55, 0.55)):
    c.pair("Head", 0.089, 0.155, -0.171, -0.152, 1.504, 1.542, c.mat("Cheek", rgb))


def brows(c, mat, thick=0.016):
    c.pair("Head", 0.045, 0.115, -0.166, -0.155, 1.645, 1.645 + thick, mat)


def hair_cap(c, mat, top=1.76, back_low=1.46, side_low=1.5):
    c.box("Head", -0.179, 0.179, -0.17, 0.179, 1.673, top, mat)          # ด้านบน
    c.box("Head", -0.176, 0.176, 0.132, 0.188, back_low, 1.72, mat)       # ท้ายทอย
    c.pair("Head", 0.146, 0.186, -0.11, 0.17, side_low, 1.71, mat)        # ข้าง


# ---------------------------------------------------------------- 6 ตัวละคร
def make_tawan():      # ชาย 1: หนุ่มสะพายเป้ ผมตั้ง เสื้อยืดส้ม ขาสั้นยีนส์
    c = Char("Tawan", 1.0)
    skin = c.mat("Skin", (0.96, 0.76, 0.6)); shirt = c.mat("Shirt", (0.95, 0.55, 0.18))
    jeans = c.mat("Jeans", (0.24, 0.38, 0.62)); shoes = c.mat("Sneakers", (0.93, 0.93, 0.93))
    hair = c.mat("Hair", (0.36, 0.22, 0.12)); bag = c.mat("Backpack", (0.27, 0.5, 0.36))
    dark = c.mat("Strap", (0.16, 0.2, 0.18)); red = c.mat("ShoeStripe", (0.85, 0.2, 0.2))
    body(c, skin, shirt, jeans, shoes, long_sleeve=False, shorts=True)
    c.pair("Shin", 0.02, 0.187, -0.165, 0.098, 0.03, 0.06, red)
    hair_cap(c, hair, top=1.77, back_low=1.5)
    for i, x in enumerate((-0.13, -0.06, 0.01, 0.08, 0.13)):              # ผมตั้งเป็นหนาม
        c.box("Head", x - 0.035, x + 0.035, -0.15 + 0.03 * (i % 2), 0.1, 1.76, 1.8 + 0.02 * (i % 3), hair)
    c.box("Head", -0.14, 0.05, -0.185, -0.165, 1.68, 1.73, hair)          # ผมหน้าม้าปัดข้าง
    brows(c, hair)
    c.box("Spine", -0.15, 0.15, 0.122, 0.235, 0.96, 1.3, bag)             # เป้
    c.box("Spine", -0.1, 0.1, 0.235, 0.26, 1.0, 1.15, dark)
    c.pair("Spine", 0.095, 0.135, -0.13, 0.13, 1.25, 1.37, dark)          # สายเป้
    return c


def make_mek():        # ชาย 2: ลุงหัวล้าน เครายาวขาว เสื้อกั๊กน้ำตาล ถือไม้เท้า
    c = Char("LungMek", 0.95)
    skin = c.mat("Skin", (0.85, 0.62, 0.45)); shirt = c.mat("Shirt", (0.9, 0.86, 0.74))
    pants = c.mat("Pants", (0.42, 0.43, 0.46)); shoes = c.mat("Shoes", (0.35, 0.22, 0.14))
    vest = c.mat("Vest", (0.5, 0.33, 0.2)); white = c.mat("WhiteHair", (0.93, 0.93, 0.9))
    wood = c.mat("Cane", (0.42, 0.27, 0.15)); btn = c.mat("Button", (0.85, 0.7, 0.3))
    body(c, skin, shirt, pants, shoes)
    c.box("Spine", -0.215, -0.045, -0.13, 0.13, 0.95, 1.365, vest)        # เสื้อกั๊กเปิดหน้า
    c.box("Spine", 0.045, 0.215, -0.13, 0.13, 0.95, 1.365, vest)
    c.box("Spine", -0.215, 0.215, -0.05, 0.13, 0.95, 1.365, vest)
    for z in (1.02, 1.12, 1.22):
        c.box("Spine", 0.05, 0.08, -0.137, -0.128, z, z + 0.03, btn)
    c.pair("Head", 0.164, 0.19, -0.06, 0.16, 1.47, 1.64, white)           # ผมข้างหู
    c.box("Head", -0.176, 0.176, 0.155, 0.182, 1.47, 1.62, white)
    c.box("Head", -0.12, 0.12, -0.185, -0.155, 1.4, 1.49, white)          # เครา
    c.box("Head", -0.07, 0.07, -0.19, -0.16, 1.33, 1.41, white)
    c.box("Head", -0.085, 0.085, -0.19, -0.16, 1.49, 1.515, white)        # หนวด
    brows(c, white, 0.024)
    c.box("Hand.R", -0.29, -0.255, -0.11, -0.075, 0.0, 0.86, wood)        # ไม้เท้า
    c.box("Hand.R", -0.3, -0.21, -0.115, -0.07, 0.83, 0.87, wood)
    return c


def make_krit():       # ชาย 3: คนตัดไม้ตัวใหญ่ เคราดำ หมวกไหมพรม เสื้อแดงลาย สายเอี๊ยม
    c = Char("Krit", 1.06, shoulder=0.305, torso_w=0.238, hip_w=0.112)
    skin = c.mat("Skin", (0.93, 0.72, 0.55)); shirt = c.mat("Shirt", (0.78, 0.2, 0.17))
    stripe = c.mat("ShirtStripe", (0.5, 0.1, 0.1)); pants = c.mat("Pants", (0.4, 0.3, 0.22))
    boots = c.mat("Boots", (0.2, 0.14, 0.1)); beanie = c.mat("Beanie", (0.25, 0.5, 0.3))
    beard = c.mat("Beard", (0.15, 0.1, 0.07)); strap = c.mat("Suspender", (0.18, 0.28, 0.2))
    body(c, skin, shirt, pants, boots)
    for z in (1.0, 1.15, 1.3):                                            # ลายเสื้อ
        c.box("Spine", -0.243, 0.243, -0.127, 0.127, z, z + 0.035, stripe)
    for z in (1.18, 0.98):
        c.pair("UpperArm" if z > 1.1 else "Forearm", 0.24, 0.371 if z > 1.1 else 0.362, -0.08, 0.08, z, z + 0.03, stripe)
    c.pair("Shin", 0.025, 0.2, -0.09, 0.09, 0.09, 0.27, boots)            # บูตยาว
    c.pair("Spine", 0.08, 0.125, -0.13, 0.13, 0.9, 1.366, strap)          # สายเอี๊ยม
    c.box("Hips", -0.243, 0.243, -0.118, 0.118, 0.87, 0.912, strap)
    c.box("Head", -0.176, 0.176, -0.168, 0.168, 1.66, 1.81, beanie)       # หมวกไหมพรม
    c.box("Head", -0.182, 0.182, -0.174, 0.174, 1.65, 1.7, c.mat("BeanieFold", (0.18, 0.38, 0.22)))
    c.box("Head", -0.03, 0.03, -0.03, 0.03, 1.81, 1.85, c.mat("Pompom", (0.9, 0.9, 0.85)))
    c.box("Head", -0.172, 0.172, -0.178, -0.15, 1.4, 1.49, beard)          # เคราเต็มหน้า
    c.pair("Head", 0.15, 0.18, -0.16, 0.05, 1.4, 1.6, beard)
    c.box("Head", -0.09, 0.09, -0.19, -0.16, 1.515, 1.54, beard)
    brows(c, beard, 0.022)
    return c


def make_mali():       # หญิง 1: เด็กสาวผมแกละ ชุดเดรสชมพูคอปกขาว ถุงเท้าขาว
    c = Char("Mali", 0.86)
    skin = c.mat("Skin", (0.98, 0.8, 0.66)); dress = c.mat("Dress", (0.95, 0.52, 0.62))
    white = c.mat("Collar", (0.97, 0.97, 0.95)); shoes = c.mat("Shoes", (0.8, 0.15, 0.17))
    hair = c.mat("Hair", (0.08, 0.06, 0.06)); tie = c.mat("HairTie", (0.95, 0.85, 0.2))
    body(c, skin, dress, dress, shoes, long_sleeve=False, bare_thigh=True)
    c.pair("UpperArm", 0.2, 0.345, -0.085, 0.085, 1.22, 1.37, dress)      # แขนตุ๊กตา
    c.box("Hips", -0.235, 0.235, -0.145, 0.145, 0.56, 0.9, dress)        # กระโปรง
    c.box("Hips", -0.24, 0.24, -0.15, 0.15, 0.56, 0.6, white)
    c.box("Spine", -0.15, 0.15, -0.132, -0.122, 1.29, 1.363, white)       # คอปก
    c.pair("Shin", 0.022, 0.185, -0.085, 0.085, 0.09, 0.3, white)  # ถุงเท้า
    hair_cap(c, hair, top=1.77, back_low=1.44, side_low=1.48)
    c.box("Head", -0.15, 0.15, -0.185, -0.16, 1.67, 1.73, hair)           # หน้าม้า
    c.pair("Head", 0.19, 0.27, 0.0, 0.11, 1.42, 1.68, hair)               # ผมแกละ
    c.pair("Head", 0.18, 0.21, 0.01, 0.1, 1.62, 1.66, tie)
    cheeks(c)
    return c


def make_pim():        # หญิง 2: แม่ค้าผมมวย เสื้อเหลือง กระโปรงฟ้า หิ้วตะกร้าดอกไม้
    c = Char("Pim", 0.98)
    skin = c.mat("Skin", (0.9, 0.68, 0.5)); blouse = c.mat("Blouse", (0.97, 0.8, 0.3))
    skirt = c.mat("Skirt", (0.26, 0.38, 0.65)); shoes = c.mat("Sandals", (0.5, 0.32, 0.18))
    hair = c.mat("Hair", (0.25, 0.15, 0.09)); wicker = c.mat("Basket", (0.72, 0.55, 0.3))
    body(c, skin, blouse, skirt, shoes, long_sleeve=False)
    c.box("Hips", -0.235, 0.235, -0.145, 0.145, 0.3, 0.9, skirt)          # กระโปรงยาว
    c.box("Hips", -0.24, 0.24, -0.15, 0.15, 0.3, 0.34, c.mat("SkirtHem", (0.95, 0.95, 0.9)))
    c.box("Spine", -0.212, 0.212, -0.127, 0.127, 0.9, 0.95, c.mat("Sash", (0.85, 0.35, 0.3)))
    hair_cap(c, hair, top=1.76, back_low=1.5)
    c.box("Head", -0.09, 0.09, 0.08, 0.24, 1.7, 1.86, hair)               # มวยผม
    c.box("Head", 0.07, 0.13, 0.15, 0.17, 1.8, 1.82, c.mat("HairPin", (0.9, 0.2, 0.3)))
    c.pair("Head", 0.169, 0.19, -0.04, -0.015, 1.47, 1.5, c.mat("Earring", (0.95, 0.8, 0.3)))
    c.box("Forearm.L", 0.335, 0.5, -0.1, 0.1, 0.84, 0.97, wicker)         # ตะกร้า
    c.box("Forearm.L", 0.33, 0.36, -0.02, 0.02, 0.97, 1.1, wicker)
    c.box("Forearm.L", 0.36, 0.47, -0.07, 0.07, 0.97, 1.0, c.mat("Leaves", (0.3, 0.6, 0.3)))
    c.box("Forearm.L", 0.37, 0.41, -0.06, -0.02, 0.99, 1.03, c.mat("FlowerRed", (0.9, 0.25, 0.3)))
    c.box("Forearm.L", 0.43, 0.47, 0.01, 0.05, 0.99, 1.03, c.mat("FlowerYellow", (1, 0.85, 0.2)))
    cheeks(c, (0.9, 0.5, 0.45))
    return c


def make_noi():        # หญิง 3: ยายผมหงอกมวย แว่นตา ผ้าคลุมไหล่ม่วง ผ้าถุงเขียว
    c = Char("YaiNoi", 0.9)
    skin = c.mat("Skin", (0.88, 0.66, 0.5)); blouse = c.mat("Blouse", (0.6, 0.42, 0.66))
    shawl = c.mat("Shawl", (0.42, 0.25, 0.48)); sarong = c.mat("Sarong", (0.22, 0.45, 0.36))
    gold = c.mat("Gold", (0.9, 0.72, 0.3)); shoes = c.mat("Sandals", (0.4, 0.26, 0.16))
    grey = c.mat("Hair", (0.78, 0.78, 0.8))
    body(c, skin, blouse, sarong, shoes)
    c.box("Hips", -0.228, 0.228, -0.138, 0.138, 0.14, 0.9, sarong)        # ผ้าถุงยาว
    for z in (0.3, 0.6):
        c.box("Hips", -0.232, 0.232, -0.142, 0.142, z, z + 0.035, gold)
    c.box("Spine", -0.226, 0.226, -0.135, 0.135, 1.17, 1.372, shawl)     # ผ้าคลุมไหล่
    c.box("Spine", -0.08, 0.08, -0.14, -0.13, 1.05, 1.18, shawl)
    c.pair("UpperArm", 0.2, 0.345, -0.082, 0.082, 1.22, 1.37, shawl)
    hair_cap(c, grey, top=1.75, back_low=1.52)
    c.box("Head", -0.075, 0.075, 0.12, 0.25, 1.62, 1.77, grey)            # มวยผม
    c.pair("Head", 0.045, 0.115, -0.178, -0.168, 1.555, 1.565, gold)      # แว่นตา
    c.pair("Head", 0.045, 0.115, -0.178, -0.168, 1.632, 1.642, gold)
    c.pair("Head", 0.045, 0.055, -0.178, -0.168, 1.555, 1.642, gold)
    c.pair("Head", 0.105, 0.115, -0.178, -0.168, 1.555, 1.642, gold)
    c.box("Head", -0.045, 0.045, -0.178, -0.168, 1.6, 1.61, gold)
    c.pair("Head", 0.115, 0.175, -0.172, -0.162, 1.6, 1.61, gold)
    cheeks(c, (0.88, 0.5, 0.48))
    return c


CHARS = [make_tawan, make_mek, make_krit, make_mali, make_pim, make_noi]

# ---------------------------------------------------------------- rig + mesh
def bone_table(c):
    s, hw = c.sx, c.hw
    return [
        ("Root", None, (0, 0, 0), (0, 0.235, 0)),
        ("Hips", "Root", (0, 0, 0.827), (0, 0, 0.94)),
        ("Spine", "Hips", (0, 0, 0.893), (0, 0, 1.363)),
        ("Head", "Spine", (0, 0, 1.391), (0, 0, 1.739)),
        ("UpperArm.L", "Spine", (s, 0, 1.354), (s, 0, 1.128)),
        ("Forearm.L", "UpperArm.L", (s, 0, 1.128), (s, 0, 0.902)),
        ("Hand.L", "Forearm.L", (s, 0, 0.902), (s, 0, 0.79)),
        ("UpperArm.R", "Spine", (-s, 0, 1.354), (-s, 0, 1.128)),
        ("Forearm.R", "UpperArm.R", (-s, 0, 1.128), (-s, 0, 0.902)),
        ("Hand.R", "Forearm.R", (-s, 0, 0.902), (-s, 0, 0.79)),
        ("Thigh.L", "Hips", (hw, 0, 0.827), (hw, 0, 0.461)),
        ("Shin.L", "Thigh.L", (hw, 0, 0.461), (hw, 0, 0.056)),
        ("Thigh.R", "Hips", (-hw, 0, 0.827), (-hw, 0, 0.461)),
        ("Shin.R", "Thigh.R", (-hw, 0, 0.461), (-hw, 0, 0.056)),
    ]


def build(c, offset_x):
    h = c.h
    arm_data = bpy.data.armatures.new(c.name + "Rig")
    rig = bpy.data.objects.new(c.name + "Rig", arm_data)
    scene.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")
    for name, parent, head, tail in bone_table(c):
        b = arm_data.edit_bones.new(name)
        b.head = Vector(head) * h
        b.tail = Vector(tail) * h
        b.roll = 0
        if parent:
            b.parent = arm_data.edit_bones[parent]
            b.use_connect = False
    bpy.ops.object.mode_set(mode="OBJECT")

    mesh = bpy.data.meshes.new(c.name + "Body")
    body_obj = bpy.data.objects.new(c.name + "Body", mesh)
    scene.collection.objects.link(body_obj)
    keys = list(c.mats)
    for k in keys:
        m = bpy.data.materials.new(f"{c.name}_{k}")
        m.use_nodes = True
        bsdf = m.node_tree.nodes.get("Principled BSDF")
        rgb = c.mats[k]
        bsdf.inputs["Base Color"].default_value = (*rgb, 1)
        bsdf.inputs["Roughness"].default_value = 0.85
        m.diffuse_color = (*rgb, 1)
        mesh.materials.append(m)

    bm = bmesh.new()
    deform = bm.verts.layers.deform.verify()
    groups = {}
    for name, *_ in bone_table(c):
        groups[name] = body_obj.vertex_groups.new(name=name).index
    for bone, mn, mx, mat in c.boxes:
        x0, y0, z0 = (v * h for v in mn)
        x1, y1, z1 = (v * h for v in mx)
        vs = [bm.verts.new((x, y, z)) for x in (x0, x1) for y in (y0, y1) for z in (z0, z1)]
        for v in vs:
            v[deform][groups[bone]] = 1.0
        faces = [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]
        for f in faces:
            face = bm.faces.new([vs[i] for i in f])
            face.material_index = keys.index(mat)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(mesh)
    bm.free()
    for p in mesh.polygons:
        p.use_smooth = False

    body_obj.parent = rig
    mod = body_obj.modifiers.new("Armature", "ARMATURE")
    mod.object = rig
    rig.location.x = offset_x
    return rig, body_obj

# ---------------------------------------------------------------- animation
def world_rot(rig, bone, axis, deg):
    """หมุนกระดูกรอบแกนในโลก (ตอนท่ายืนตรง) แปลงเป็น quaternion ในแกนของกระดูก"""
    rest = rig.data.bones[bone].matrix_local.to_3x3()
    r = Matrix.Rotation(math.radians(deg), 3, axis)
    return (rest.inverted() @ r @ rest).to_quaternion()


def key_pose(rig, frame, pose, hip_up=0.0):
    for pb in rig.pose.bones:
        pb.rotation_mode = "QUATERNION"
        q = Quaternion()
        for axis, deg in pose.get(pb.name, []):
            q = world_rot(rig, pb.name, axis, deg) @ q
        pb.rotation_quaternion = q
        pb.keyframe_insert("rotation_quaternion", frame=frame)
    hips = rig.pose.bones["Hips"]
    hips.location = (0, hip_up, 0)             # แกน Y ของ Hips ชี้ขึ้น
    hips.keyframe_insert("location", frame=frame)


def make_action(rig, name, frames):
    ad = rig.animation_data or rig.animation_data_create()
    act = bpy.data.actions.new(f"{rig.name[:-3]}_{name}")
    ad.action = act
    for f, pose, up in frames:
        key_pose(rig, f, pose, up)
    track = ad.nla_tracks.new()
    track.name = name
    strip = track.strips.new(name, int(frames[0][0]), act)
    strip.name = name
    ad.action = None
    return act


def anims(rig, c):
    X, Y, Z = "X", "Y", "Z"
    old = c.name in ("LungMek", "YaiNoi")
    lean = 6 if old else 0
    # Idle: หายใจ เอียงตัวเล็กน้อย มองซ้ายขวา (90 เฟรม)
    idle = []
    for f, head_turn, sway in ((0, 0, 0), (30, 12, 1.5), (60, -10, -1.5), (90, 0, 0)):
        idle.append((f, {"Spine": [(X, -lean), (Y, sway)], "Head": [(Z, head_turn), (X, -2 if old else 0)],
                         "UpperArm.L": [(Y, -4)], "UpperArm.R": [(Y, 4)],
                         "Forearm.L": [(X, -6)], "Forearm.R": [(X, -6)]}, 0.006 if f in (30, 60) else 0.0))
    make_action(rig, "Idle", idle)
    # Walk: ก้าวเดินวนลูป 24 เฟรม (0.8 วินาที)
    leg, arm = (20, 14) if old else (28, 22)
    walk = []
    for f in range(0, 25, 3):
        t = f / 24 * 2 * math.pi
        sw = math.sin(t)
        knee_l = max(0.0, -math.cos(t)) * (30 if old else 40)
        knee_r = max(0.0, math.cos(t)) * (30 if old else 40)
        walk.append((f, {
            "Thigh.L": [(X, -leg * sw)], "Thigh.R": [(X, leg * sw)],
            "Shin.L": [(X, knee_l)], "Shin.R": [(X, knee_r)],
            "UpperArm.L": [(X, arm * sw), (Y, -4)], "UpperArm.R": [(X, -arm * sw), (Y, 4)],
            "Forearm.L": [(X, -12)], "Forearm.R": [(X, -12)],
            "Spine": [(X, -4 - lean), (Z, 4 * sw)], "Head": [(Z, -3 * sw)],
        }, 0.025 * abs(math.cos(t)) * (0.6 if old else 1.0)))
    make_action(rig, "Walk", walk)
    # Wave: โบกมือขวา (48 เฟรม)
    wave = []
    for f, raise_, flap in ((0, 0, 0), (8, 150, 0), (16, 150, 25), (24, 150, -25), (32, 150, 25), (40, 150, 0), (48, 0, 0)):
        wave.append((f, {"UpperArm.R": [(Y, raise_)], "Forearm.R": [(Y, flap if raise_ else 0)],
                         "Head": [(Z, 6 if raise_ else 0)], "Spine": [(X, -lean)]}, 0.0))
    make_action(rig, "Wave", wave)

# ---------------------------------------------------------------- run
made = []
for i, fn in enumerate(CHARS):
    c = fn()
    rig, body_obj = build(c, i * 1.0)
    anims(rig, c)
    made.append((c, rig, body_obj))

# export แต่ละตัวเป็น FBX แยกไฟล์
for c, rig, body_obj in made:
    ox = rig.location.x
    rig.location.x = 0
    bpy.ops.object.select_all(action="DESELECT")
    rig.select_set(True); body_obj.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(OUT_FBX, f"Villager_{c.name}.fbx"),
        use_selection=True, object_types={"ARMATURE", "MESH"},
        add_leaf_bones=False, bake_anim=True, bake_anim_use_all_actions=False,
        bake_anim_use_nla_strips=True, bake_anim_force_startend_keying=True,
        bake_anim_simplify_factor=0.0, mesh_smooth_type="FACE")
    rig.location.x = ox
    print("EXPORTED", c.name, len(c.boxes), "boxes")

# กล้อง/ไฟสำหรับดูตัวอย่าง
cam = bpy.data.objects.new("PreviewCam", bpy.data.cameras.new("PreviewCam"))
scene.collection.objects.link(cam)
cam.location = (2.5, -7.5, 1.3); cam.rotation_euler = (math.radians(88), 0, 0)
cam.data.lens = 45
scene.camera = cam
sun = bpy.data.objects.new("PreviewSun", bpy.data.lights.new("PreviewSun", "SUN"))
sun.data.energy = 3.5; sun.rotation_euler = (math.radians(50), math.radians(10), math.radians(30))
scene.collection.objects.link(sun)
world = bpy.data.worlds.new("World"); world.use_nodes = True
world.node_tree.nodes["Background"].inputs[0].default_value = (0.55, 0.6, 0.68, 1)
world.node_tree.nodes["Background"].inputs[1].default_value = 0.8
scene.world = world
bpy.ops.wm.save_as_mainfile(filepath=OUT_BLEND)
print("SAVED", OUT_BLEND)

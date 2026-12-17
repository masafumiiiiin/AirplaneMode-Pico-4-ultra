import bpy, math, os, sys
from mathutils import Vector
import numpy as np

OUT = os.path.join(os.path.dirname(__file__), 'assets')
MODELS = os.path.join(OUT, 'Models')
TEX = os.path.join(OUT, 'Textures')
os.makedirs(MODELS, exist_ok=True)
os.makedirs(TEX, exist_ok=True)

def material(name, color, metallic=0, roughness=.4, image=None):
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    mat.diffuse_color = (*color, 1)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get('Principled BSDF')
    bsdf.inputs['Base Color'].default_value = (*color, 1)
    bsdf.inputs['Metallic'].default_value = metallic
    bsdf.inputs['Roughness'].default_value = roughness
    if image:
        node = mat.node_tree.nodes.new('ShaderNodeTexImage')
        node.image = bpy.data.images.load(image, check_existing=True)
        mat.node_tree.links.new(node.outputs['Color'], bsdf.inputs['Base Color'])
    return mat

def textured(name, rgb, seed, grain=.08):
    path = os.path.join(TEX, name + '_2048.png')
    if not os.path.exists(path):
        n=2048; rng=np.random.default_rng(seed)
        noise=rng.normal(0, grain, (n,n)).astype(np.float32)
        y=np.arange(n,dtype=np.float32)[:,None]
        x=np.arange(n,dtype=np.float32)[None,:]
        weave=(np.sin(x*.56)*np.sin(y*.73))*.022
        v=np.clip(noise+weave, -.18,.18)
        a=np.empty((n,n,4),dtype=np.float32)
        for i,c in enumerate(rgb): a[:,:,i]=np.clip(c+v,0,1)
        a[:,:,3]=1
        img=bpy.data.images.new(name,width=n,height=n,alpha=True)
        img.pixels.foreach_set(a.reshape(-1))
        img.filepath_raw=path; img.file_format='PNG'; img.save()
        bpy.data.images.remove(img)
    return path

navytex=textured('NavyLeather',(0.038,.078,.14),7,.035)
browntex=textured('CognacLeather',(.31,.145,.07),11,.052)
papertex=textured('IvoryPaper',(.86,.79,.68),15,.018)
metalltex=textured('BrushedMetal',(.39,.45,.50),19,.018)
navy=material('NavyLeather',(.04,.08,.14),0,.78,navytex)
brown=material('CognacLeather',(.31,.15,.07),0,.75,browntex)
paper=material('IvoryPaper',(.88,.81,.69),0,.87,papertex)
brass=material('BrushedGold',(.65,.43,.14),.8,.23)
darkgold=material('EmbossedGold',(.83,.62,.28),.68,.28)
rubber=material('DarkRubber',(.025,.035,.05),0,.7)
white=material('AirframePearl',(.86,.91,.93),.28,.21)
steel=material('BrushedMetal',(.38,.45,.50),.75,.3,metalltex)
glass=material('OceanGlass',(.05,.17,.29),.22,.12)
screen=material('TerminalScreen',(.018,.07,.12),.12,.18)
red=material('TravelStickerRed',(.48,.08,.11),0,.62)
blue=material('TravelStickerBlue',(.06,.21,.4),0,.55)
earth=material('NASA_BlueMarble',(.5,.5,.5),.08,.28,os.path.join(TEX,'NASA_BlueMarble_2048.png'))

def clear():
    bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete(use_global=False)

def assign(obj, mat): obj.data.materials.append(mat); return obj

def cube(name, loc, scale, mat, bevel=0):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc)
    o=bpy.context.object; o.name=name
    o.dimensions=scale; bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    if bevel:
        mod=o.modifiers.new('Machined rounded edge','BEVEL'); mod.width=bevel; mod.segments=3
        mod.affect='EDGES'
        mod=o.modifiers.new('Weighted normals','WEIGHTED_NORMAL')
    return assign(o,mat)

def cyl(name, loc, radius, depth, mat, vertices=48, rotation=None):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices,radius=radius,depth=depth,location=loc)
    o=bpy.context.object; o.name=name
    if rotation:o.rotation_euler=rotation
    bevel=o.modifiers.new('Soft metal rim','BEVEL');bevel.width=min(radius*.18,.003);bevel.segments=3
    o.modifiers.new('Weighted normals','WEIGHTED_NORMAL')
    return assign(o,mat)

def sphere(name, loc, radius, mat, segments=64,rings=32):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segments,ring_count=rings,radius=radius,location=loc)
    o=bpy.context.object; o.name=name; assign(o,mat)
    bpy.ops.object.shade_smooth();return o

def torus(name,loc,major,minor,mat,rotation=None):
    bpy.ops.mesh.primitive_torus_add(major_radius=major,minor_radius=minor,major_segments=96,minor_segments=12,location=loc)
    o=bpy.context.object;o.name=name
    if rotation:o.rotation_euler=rotation
    assign(o,mat);bpy.ops.object.shade_smooth();return o

def tube(name, points, radius, mat):
    curve=bpy.data.curves.new(name,'CURVE');curve.dimensions='3D';curve.bevel_depth=radius;curve.bevel_resolution=3
    spline=curve.splines.new('POLY');spline.points.add(len(points)-1)
    for p,v in zip(spline.points,points):p.co=(v[0],v[1],v[2],1)
    obj=bpy.data.objects.new(name,curve);bpy.context.collection.objects.link(obj);assign(obj,mat);return obj

def text(name,body,loc,size,mat,rot=None,align='CENTER'):
    c=bpy.data.curves.new(name,'FONT');c.body=body;c.size=size;c.extrude=.00012;c.bevel_depth=.00004;c.align_x=align
    o=bpy.data.objects.new(name,c);bpy.context.collection.objects.link(o);o.location=loc
    if rot:o.rotation_euler=rot
    assign(o,mat);return o

def export(name):
    path=os.path.join(MODELS,name+'.fbx')
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(filepath=path,use_selection=True,apply_unit_scale=True,axis_forward='-Z',axis_up='Y',path_mode='COPY',embed_textures=False,add_leaf_bones=False)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(MODELS,name+'.blend'))
    print('EXPORTED',name,len(bpy.context.scene.objects),os.path.getsize(path))

def passport():
    clear()
    cube('Pages_cream_edges',(0,.003,.011),(.153,.206,.018),paper,.004)
    cube('Back_navy_leather',(0,0,.002),(.165,.217,.004),navy,.003)
    cube('Cover_navy_leather',(0,0,.022),(.165,.217,.005),navy,.003)
    cube('Spine_ribbed',(-.081,0,.012),(.008,.217,.025),navy,.002)
    for y in np.linspace(-.095,.095,17):
        cube('Page_foil_edge',(0,y,.006),(.147,.00028,.00045),paper,0)
    # Gold framed emblem and wing lines, raised from the cover.
    torus('Globe_emblem_ring',(0,.016,.026),.027,.0008,darkgold)
    for x in [-.012,0,.012]:
        tube('Globe_meridian',[(x*math.cos(t),.016+.027*math.sin(t),.0262) for t in np.linspace(-math.pi/2,math.pi/2,24)],.0005,darkgold)
    for dy in [-.011,0,.011]:
        w=.026*math.sqrt(1-(dy/.027)**2) if abs(dy)<.027 else .001
        tube('Globe_parallel',[(-w,.016+dy,.0262),(w,.016+dy,.0262)],.0005,darkgold)
    text('Cover_title','AIRPLANE MODE',(0,-.055,.0265),.0085,darkgold)
    text('Cover_subtitle','STUDY PASSPORT',(0,-.074,.0265),.0045,darkgold)
    export('Passport_Prototype')

def globe():
    clear()
    cyl('Pedestal_heavy_brass',(0,0,.008),.061,.016,brass)
    cyl('Pedestal_inlay',(0,0,.018),.047,.004,darkgold)
    cyl('Globe_axis',(0,0,.068),.004,.085,brass,32)
    torus('Meridian_arch',(0,0,.11),.077,.002,brass,rotation=(math.pi/2,0,0))
    sph=sphere('NASA_Earth_sphere',(0,0,.11),.071,earth,128,64)
    sph.rotation_euler[2]=math.radians(25)
    torus('Equator_mark',(0,0,.11),.0725,.00075,darkgold)
    # Decorative curved route, deliberately not labeled as real route data.
    route=[]
    for t in np.linspace(0,1,36):
        ang=-.7+t*2.15
        route.append((.073*math.cos(ang),.002+ .015*math.sin(t*math.pi),.11+.073*math.sin(ang)))
    tube('Simulated_route_arc',route,.00085,darkgold)
    for p in [route[0],route[-1]]:sphere('Route_beacon',p,.003,darkgold,16,8)
    export('Globe_Prototype')

def suitcase():
    clear()
    cube('Case_leather_shell',(0,0,.071),(.195,.152,.137),brown,.015)
    cube('Case_front_lid',(0,-.075,.072),(.185,.010,.128),brown,.007)
    for x in [-.083,.083]:
        cube('Vertical_leather_strap',(x,-.081,.073),(.013,.004,.13),navy,.002)
        cube('Buckled_gold_hardware',(x,-.084,.094),(.019,.004,.015),brass,.002)
    for z in [.012,.135]:
        cube('Brass_edge_trim',(0,-.08,z),(.174,.004,.003),brass,.001)
    for x in [-.09,.09]:
        for z in [.017,.123]:sphere('Rivet',(x,-.083,z),.003,brass,16,8)
    tube('Handle_arc',[(-.028,0,.144),(-.026,0,.166),(-.016,0,.174),(.016,0,.174),(.026,0,.166),(.028,0,.144)],.006,navy)
    for x in [-.026,.026]:cube('Handle_anchor',(x,0,.142),(.019,.014,.006),brass,.002)
    cube('Neutral_travel_patch',(-.031,-.086,.059),(.051,.001,.035),paper,.002)
    text('Patch_lettering','AM',(-.031,-.087,.054),.012,blue,rot=(math.pi/2,0,0))
    cube('Blue_stamp_patch',(.048,-.086,.069),(.033,.001,.031),blue,.002)
    export('CollectionCase_Prototype')

def airplane():
    clear()
    # Display model, neutral brand; axis Y is nose-to-tail.
    cyl('Display_plinth',(0,0,.006),.066,.012,steel)
    cyl('Chrome_support',(0,0,.045),.003,.072,brass,24)
    body=cyl('Airframe_fuselage',(0,0,.095),.011,.164,white,48,rotation=(math.pi/2,0,0))
    sphere('Airframe_nose',(0,-.083,.095),.011,white,32,16)
    sphere('Tail_fairing',(0,.082,.095),.007,white,24,12)
    def wing(name,verts,mat):
        mesh=bpy.data.meshes.new(name);mesh.from_pydata(verts,[],[(0,1,2,3)]);mesh.update()
        o=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(o);assign(o,mat)
        solid=o.modifiers.new('Airfoil thickness','SOLIDIFY');solid.thickness=.0025
        o.modifiers.new('Weighted normals','WEIGHTED_NORMAL');return o
    wing('Main_wing_left',[(-.009,-.027,.095),(-.071,.014,.094),(-.067,.028,.094),(-.009,.009,.095)],white)
    wing('Main_wing_right',[(.009,-.027,.095),(.071,.014,.094),(.067,.028,.094),(.009,.009,.095)],white)
    wing('Tailplane_left',[(-.006,.061,.101),(-.032,.074,.101),(-.031,.083,.101),(-.006,.077,.101)],white)
    wing('Tailplane_right',[(.006,.061,.101),(.032,.074,.101),(.031,.083,.101),(.006,.077,.101)],white)
    wing('Vertical_tail',[(-.001,.057,.10),(-.001,.071,.129),(-.001,.084,.129),(-.001,.083,.101)],blue)
    for x in [-.028,.028]:
        cyl('Turbofan_nacelle',(x,.002,.084),.0065,.027,steel,32,rotation=(math.pi/2,0,0))
        cyl('Engine_dark_intake',(x,-.012,.084),.005,.001,rubber,32,rotation=(math.pi/2,0,0))
    for y in np.linspace(-.062,.052,12):
        for x in [-.0104,.0104]:sphere('Cabin_window',(x,y,.099),.0012,glass,8,4)
    export('Airplane_Prototype')

def kiosk():
    clear()
    cube('Kiosk_body',(0,0,.08),(.205,.18,.16),steel,.012)
    cube('Front_panel',(0,-.091,.093),(.185,.006,.13),navy,.008)
    cube('Information_screen',(0,-.095,.117),(.141,.002,.069),screen,.004)
    cube('Screen_glass_edge',(0,-.097,.117),(.148,.001,.075),brass,.003)
    cube('Ticket_print_slot',(0,-.098,.048),(.091,.002,.007),rubber,.002)
    cube('Printed_pass_tip',(0,-.113,.043),(.075,.033,.0015),paper,.001)
    text('Screen_airport_code','CHECK IN',(0,-.099,.125),.009,darkgold,rot=(math.pi/2,0,0))
    for x in [-.062,-.03,0,.03,.062]:
        cube('Chrome_key',(x,-.099,.078),(.013,.003,.009),brass,.002)
    for x in [-.095,.095]:
        cube('Base_mount',(x,0,.008),(.018,.17,.016),rubber,.003)
    export('CheckInKiosk_Prototype')

for fn in [passport,globe,suitcase,airplane,kiosk]:fn()
print('STAGE02_MODEL_EXPORT_COMPLETE')

"""Build recolored, GPU-compressed texture assets offline. Requires UnityPy, numpy and Pillow>=12.
Usage: python bake-textures.py --game-data ".../Against the Storm_Data"
No game launch or runtime cache is required.
"""
import argparse,base64,gzip,hashlib,io,json,struct
from pathlib import Path
import UnityPy,numpy as np
from PIL import Image
parser=argparse.ArgumentParser();parser.add_argument('--game-data',required=True);args=parser.parse_args()
root=Path(__file__).resolve().parents[1];out=root/'assets'/'textures';out.mkdir(parents=True,exist_ok=True)
e=UnityPy.load(str(Path(args.game_data)/'sharedassets0.assets'))
models=[];prefabs=[];textures={}
for o in e.objects:
 if o.type.name=='Texture2D':textures[o.path_id]=o
 if o.type.name!='MonoBehaviour':continue
 d=o.read(check_read=False)
 try:typ=d.m_Script.read().m_Name
 except Exception:continue
 if typ in ['CampModel','MineModel','GathererHutModel','InstitutionModel'] and d.m_Name in ['Mine','Woodcutters Camp',"Trapper's Camp","Forager's Camp","Stonecutter's Camp","Academy"]:models.append((d.m_Name,o.get_raw_data()))
 if typ in ['Camp','Mine','GathererHut','Institution']:prefabs.append((o.path_id,d))
def visit(go,found):
 for c in go.m_Component:
  r=c.component
  if r.type.name=='MeshRenderer':
   for mat in r.read().m_Materials:
    if not mat.path_id:continue
    for prop,tex in mat.read().m_SavedProperties.m_TexEnvs:
     if ('albedo' in prop.lower() or 'diffuse' in prop.lower() or prop in ['_MainTex','_BaseMap']) and tex.m_Texture.path_id:
      t=tex.m_Texture.read();found.add((t.m_Name,t.m_Width,t.m_Height,tex.m_Texture.path_id))
  if r.type.name in ['Transform','RectTransform']:
   for child in r.read().m_Children:visit(child.read().m_GameObject.read(),found)
requests=set()
for name,raw in models:
 found=set()
 for pid,d in prefabs:
  if struct.pack('<iq',0,pid) in raw:visit(d.m_GameObject.read(),found)
 for n,w,h,pid in found:requests.add(('OutpostTeal-v1' if name=='Academy' else 'DeepMineViolet-v1' if name=='Mine' else 'GatheringCyan-v1',n,w,h,pid))
def tint(image,palette):
 pixels=np.array(image,dtype=np.uint8);changed=0
 for start in range(0,len(pixels),256):
  chunk=pixels[start:start+256];rgb=chunk[:,:,:3].astype(np.float32)/255
  v=rgb.max(axis=2);lo=rgb.min(axis=2);delta=v-lo;safe=np.maximum(delta,1e-9);sat=delta/np.maximum(v,1e-9)
  r,g,b=rgb[:,:,0],rgb[:,:,1],rgb[:,:,2]
  hue=np.where(v==r,(g-b)/safe,np.where(v==g,(b-r)/safe+2,(r-g)/safe+4))/6
  hue=np.mod(hue,1);violet=palette.startswith('Deep');mask=((hue<(.17 if violet else .095))|(hue>.97))&(sat>.38)&(v>.28)
  if palette.startswith('Outpost'):mask=((hue<.095)|(hue>.5))&(sat>.38)&(v>.28)
  if not mask.any():continue
  changed+=int(mask.sum());h=.46 if palette.startswith('Outpost') else .72 if violet else .5;s=sat*(.8 if violet else 1)
  sector=int(h*6);fraction=h*6-sector;p=v*(1-s);q=v*(1-s*fraction);t=v*(1-s*(1-fraction))
  channels=[(v,t,p),(q,v,p),(p,v,t),(p,q,v),(t,p,v),(v,p,q)][sector]
  colored=np.clip(np.rint(np.stack(channels,axis=2)*255),0,255).astype(np.uint8)
  chunk[:,:,:3][mask]=colored[mask]
 return Image.fromarray(pixels),changed
manifest=[];report=[]
for palette,name,w,h,pid in sorted(requests):
 source=textures[pid].read().image.convert('RGBA').transpose(Image.Transpose.FLIP_TOP_BOTTOM)
 image,changed=tint(source,palette);encoded=base64.b64encode(name.encode()).decode()
 if not changed:
  manifest.append(f'{palette}\t{encoded}\t{w}\t{h}\t-');print('Unchanged:',name,flush=True);continue
 payload=[];level=image
 while True:
  # BC blocks are at least 4x4, even in the final mip levels.
  padded=level
  if level.width<4 or level.height<4:
   arr=np.array(level);padded=Image.fromarray(np.pad(arr,((0,max(0,4-level.height)),(0,max(0,4-level.width)),(0,0)),mode='edge'))
  buffer=io.BytesIO();padded.save(buffer,format='DDS',pixel_format='DXT5');raw=buffer.getvalue();assert raw[84:88]==b'DXT5'
  payload.append(raw[128:])
  if level.size==(1,1):break
  level=level.resize((max(1,level.width//2),max(1,level.height//2)),Image.Resampling.BOX)
 data=b'EPT1'+struct.pack('<III',w,h,len(payload))+b''.join(payload)
 filename=hashlib.sha256((palette+'|'+name+'|'+str(w)+'x'+str(h)).encode()).hexdigest()+'.tex.gz'
 (out/filename).write_bytes(gzip.compress(data,compresslevel=6,mtime=0))
 manifest.append(f'{palette}\t{encoded}\t{w}\t{h}\t{filename}')
 report.append(dict(name=name,palette=palette,width=w,height=h,changed=changed,gpu_bytes=len(data)-16,packed_bytes=(out/filename).stat().st_size))
 print(name,palette,'packed',round((out/filename).stat().st_size/1048576,2),'MiB',flush=True)
(out/'manifest.tsv').write_text('\n'.join(manifest)+'\n',encoding='utf-8')
(out/'build-report.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
print('TOTAL',sum(x['packed_bytes'] for x in report),'bytes',flush=True)

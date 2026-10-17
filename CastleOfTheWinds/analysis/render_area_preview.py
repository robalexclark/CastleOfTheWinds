"""Render recovered scene operations and original image resources from the local application, without a browser/GDI claim."""
import io,json,sys,urllib.request
from pathlib import Path
from PIL import Image,ImageDraw
area=int(sys.argv[1]) if len(sys.argv)>1 else 0
assert area in (0,1)
base='http://127.0.0.1:5080'
with urllib.request.urlopen(base+('/api/1/first-area-scene' if area else '/api/1/opening-scene')) as response:scene=json.load(response)
assets={}
for asset in scene['assets']:
 with urllib.request.urlopen(base+'/api/1/resource/'+str(asset['resourceIndex'])) as response:
  image=Image.open(io.BytesIO(response.read()));image.load();assets[(asset['kind'],asset['resourceId'])]=image.convert('RGBA')
canvas=Image.new('RGBA',(scene['scene']['width']*32,scene['scene']['height']*32),'white');draw=ImageDraw.Draw(canvas);brushes={brush['id']:brush for brush in scene['brushes']}
for operation in scene['operations']:
 kind,resource,x,y,w,h=(operation[key] for key in ('kind','resourceId','x','y','width','height'))
 if kind==1:
  brush=brushes[resource]
  if brush['color']:draw.rectangle((x,y,x+w-1,y+h-1),fill=brush['color'])
  else:
   pattern=assets[(1,resource)];fill=Image.new('RGBA',(w,h))
   for py in range(-(y%pattern.height),h,pattern.height):
    for px in range(-(x%pattern.width),w,pattern.width):fill.paste(pattern,(px,py))
   canvas.alpha_composite(fill,(x,y))
 else:canvas.alpha_composite(assets[(kind,resource)],(x,y))
output=Path(__file__).resolve().parents[1]/'evidence/ghidra'/('first-area-preview.png' if area else 'opening-scene-preview.png');canvas.save(output)
print(f'PASS recovered scene preview: {canvas.width}x{canvas.height}, {len(scene["operations"])} operations, {len(assets)} original assets -> {output.name}; browser/GDI appearance unverified.')

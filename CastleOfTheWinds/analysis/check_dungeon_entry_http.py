"""Public entry into a generated dungeon: area2 cave mouth, area3 arrival, generated stairs and the current turn boundary."""
import contextlib,io,os,runpy,sys
from pathlib import Path
from collections import deque
BASE=os.environ.get('CASTLE_HTTP_BASE','http://127.0.0.1:5080')
os.environ['CASTLE_HTTP_BASE']=BASE
ANALYSIS=Path(__file__).resolve().parent
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(ANALYSIS/'check_opening_http.py'))
request,directions,graphics=env['request'],env['directions'],env['graphics']

def route_to(prefix,target,width=48,height=40):
    """Walkable BFS over the explored scene, treating creature cells as blocked."""
    state=request(prefix)['state'];scene=request(prefix+'/scene')['scene'];cells=scene['cells']
    actors={(o['position']['x'],o['position']['y']) for o in scene['objects'] if o['state'][0] or o['state'][1]}
    origin=(state['x'],state['y'])
    if origin==target:return []
    queue,seen,path=deque([(origin,[])]),{origin},None
    while queue and path is None:
        (x,y),route=queue.popleft()
        for action,(dx,dy) in enumerate(directions,1):
            point=(x+dx,y+dy)
            if point==target:path=route+[action];break
            if point in seen or point in actors or not(0<=point[0]<width and 0<=point[1]<height):continue
            cell=cells[point[1]*width+point[0]]
            if cell['flags']&1 or not graphics[0x10e+cell['terrain']*4]&128:continue
            seen.add(point);queue.append((point,route+[action]))
    return path

created=request('/api/games',{'attributes':[60,60,60,40],'female':False})
prefix='/api/games/'+created['id'];state=request(prefix)['state']
for _ in range(40):
    state=request(prefix+'/move',{'action':1})
    if state['area']==1:break
assert state['area']==1
route,entry=env['approach_target']((state['x'],state['y']),(24,0))
for action in route:state=request(prefix+'/move',{'action':action})
state=request(prefix+'/move',{'action':entry});assert state['area']==2

# The occupied second area guards its cave mouth; approach it without bumping the fixed creatures.
for _ in range(12):
    state=request(prefix)['state']
    assert not state['deathReason'],state['deathReason']
    path=route_to(prefix,(29,3));assert path is not None,('No route to the cave mouth',(state['x'],state['y']))
    for action in path:
        state=request(prefix+'/move',{'action':action})
        assert not state['deathReason'],state['deathReason']
    if (state['x'],state['y'])==(29,3):break
assert (state['x'],state['y'])==(29,3)
assert request(prefix+'/scene')['scene']['cells'][3*48+29]['terrain']==19

# Action9/10 are the original stair commands; a wrong stair reports the original text.
assert request(prefix+'/move',{'action':9})['message']=='No stairs up here'
state=request(prefix+'/move',{'action':10})
assert state['area']==3,state['area']
assert request(prefix)['state']['area']==3

scene=request(prefix+'/scene')['scene'];width,height=scene['width'],scene['height']
assert (width,height)==(48,48),(width,height)
cells=scene['cells']
up=[(i%width,i//width) for i,cell in enumerate(cells) if cell['terrain']==18]
down=[(i%width,i//width) for i,cell in enumerate(cells) if cell['terrain']==19]
assert (state['x'],state['y']) in up,('Arrival is not on the generated up staircase',(state['x'],state['y']),up)
assert len(down)==2,('Generated level3 must hold two down staircases',down)
actors=[(o['position']['x'],o['position']['y']) for o in scene['objects'] if o['state'][0] or o['state'][1]]
assert actors,('Generated level3 registered no creatures',len(scene['objects']))
assert scene['limitations']==[],scene['limitations']

# The turn advance depends on the clock-sampled generation, so a given run may either run or die. Generated trap
# types1..7 are connected; unrelated tile events remain a separate boundary. Level construction, arrival and the scene
# above are deterministic, and every level3 creature turn/attack arm is recovered, so creature-handler, attack and
# message refusals are never accepted; the remaining named gaps are unrecovered non-trap tile events, the still-guarded player
# bump against species outside6/7/51 and non-equipment item naming.
outcome=None
for action in [5,3,1,7,2,4,6,8]*3:
    try:
        state=request(prefix+'/move',{'action':action})
        if state['deathReason']:outcome='died:'+state['deathReason'];break
    except AssertionError as error:
        text=str(error)
        gaps=('story, shop or encounter interaction is still being reconstructed','This bump attack requires additional weapon, creature or story behavior','Expected ordinary equipment')
        assert any(gap in text for gap in gaps),text
        outcome='refused:'+next(gap for gap in gaps if gap in text);break
print('PASS generated dungeon entry HTTP: area2 cave mouth, original stair texts, area3 constructor entry on the generated up staircase, 48x48 generated scene with two down staircases, registered population and cache-consistent arrival; live turns %s.'%(outcome or 'ran through every action without refusal'))

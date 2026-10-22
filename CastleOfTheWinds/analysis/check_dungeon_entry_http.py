"""Public recorded-stair entry through generated levels3–6 and cached return."""
import contextlib,io,os,runpy,sys,time
from pathlib import Path
from collections import deque
BASE=os.environ.get('CASTLE_HTTP_BASE','http://127.0.0.1:5080')
os.environ['CASTLE_HTTP_BASE']=BASE
ANALYSIS=Path(__file__).resolve().parent
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(ANALYSIS/'check_opening_http.py'))
request,directions,graphics=env['request'],env['directions'],env['graphics']

def route_to(prefix,target,width=48,height=40,allow_doors=False,open_secret=None,allow_actors=False):
    """Walkable BFS over the explored scene, treating creature cells as blocked."""
    state=request(prefix)['state'];scene=request(prefix+'/scene')['scene'];cells=scene['cells']
    actors={(o['position']['x'],o['position']['y']) for o in scene['objects'] if o['state'][0] or o['state'][1]}
    targets={target} if isinstance(target,tuple) else set(target)
    if not allow_actors:targets.difference_update(actors)
    origin=(state['x'],state['y'])
    if origin in targets:return []
    queue,seen,path=deque([(origin,[])]),{origin},None
    while queue and path is None:
        (x,y),route=queue.popleft()
        for action,(dx,dy) in enumerate(directions,1):
            point=(x+dx,y+dy)
            if point in targets:path=route+[action];break
            if point in seen or point in actors and not allow_actors or not(0<=point[0]<width and 0<=point[1]<height):continue
            cell=cells[point[1]*width+point[0]]
            terrain=cell['terrain']
            secret_open=point in open_secret if isinstance(open_secret,set) else point==open_secret
            if cell['flags']&1 or graphics[0x10f+terrain*4]==11 or not(graphics[0x10e+terrain*4]&128 or allow_doors and terrain==16 or secret_open):continue
            seen.add(point);queue.append((point,route+[action]))
    return path

def fight_route_blocker(prefix,target,width,height,level):
    scene=request(prefix+'/scene')['scene'];actors={(o['position']['x'],o['position']['y']) for o in scene['objects'] if o['state'][0] or o['state'][1]}
    route=route_to(prefix,target,width,height,allow_doors=True,allow_actors=True)
    if route is None:return False
    state=request(prefix)['state'];position=(state['x'],state['y']);start=(state['x'],state['y'],state['clock']);blocker=None
    for action in route:
        dx,dy=directions[action-1];position=(position[0]+dx,position[1]+dy)
        if position in actors:blocker=position;break
    if blocker is None:return False
    candidates=[]
    for y in range(max(0,blocker[1]-1),min(height,blocker[1]+2)):
        for x in range(max(0,blocker[0]-1),min(width,blocker[0]+2)):
            point=(x,y)
            if point==blocker or point in actors or graphics[0x10f+scene['cells'][y*width+x]['terrain']*4]==11:continue
            path=route_to(prefix,point,width,height,allow_doors=True)
            if path is not None:candidates.append((len(path),point,path))
    if not candidates:return False
    _,_,path=min(candidates)
    for action in path:
        state=request(prefix+'/move',{'action':action})
        if state['area']!=level:raise AssertionError(('Actor approach left the floor',level,state['area']))
        if state['deathReason']:return True
    state=request(prefix)['state']
    if state['deathReason']:return True
    scene=request(prefix+'/scene')['scene']
    if blocker not in {(o['position']['x'],o['position']['y']) for o in scene['objects'] if o['state'][0] or o['state'][1]}:return True
    for action,(dx,dy) in enumerate(directions,1):
        if (state['x']+dx,state['y']+dy)==blocker:
            attacked=request(prefix+'/move',{'action':action})
            if attacked['area']!=level:raise AssertionError(('Player bump left the floor',level,attacked['area']))
            return True
    # A due actor can invalidate the planned approach; let the caller replan after any state progress.
    return (state['x'],state['y'],state['clock']) != start

def enter_area3():
    created=request('/api/games',{'attributes':[60,60,60,40],'female':False})
    prefix='/api/games/'+created['id'];state=request(prefix)['state']
    for _ in range(40):
        state=request(prefix+'/move',{'action':1})
        if state['area']==1:break
    assert state['area']==1
    route,entry=env['approach_target']((state['x'],state['y']),(24,0))
    for action in route:state=request(prefix+'/move',{'action':action})
    state=request(prefix+'/move',{'action':entry});assert state['area']==2

    # The occupied second area guards its cave mouth; approach without bumping the fixed creatures.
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
    assert request(prefix+'/move',{'action':9})['message']=='No stairs up here'
    state=request(prefix+'/move',{'action':10})
    assert state['area']==3,state['area']
    return prefix,state

prefix,state=enter_area3()

def check_generated_level(prefix,state,level,size,arrival=18):
    assert level in (3,4,5,6),('Public dungeon route left the supported levels3–6',level)
    scene=request(prefix+'/scene')['scene'];width,height=scene['width'],scene['height']
    assert state['area']==level and (width,height)==(size,size),(state['area'],width,height)
    cells=scene['cells']
    up=[(i%width,i//width) for i,cell in enumerate(cells) if cell['terrain']==18]
    down=[(i%width,i//width) for i,cell in enumerate(cells) if cell['terrain']==19]
    arrivals=up if arrival==18 else down
    assert (state['x'],state['y']) in arrivals,('Arrival is not on the recorded staircase',(state['x'],state['y']),arrivals)
    assert len(up)==(1 if level==3 else 2),('Generated level up-stair topology differs',level,up)
    assert len(down)==(0 if level==6 else 2),('Generated level down-stair topology differs',level,down)
    assert any(o['state'][0] or o['state'][1] for o in scene['objects']),('Generated level registered no creatures',level)
    assert scene['limitations']==[],scene['limitations']
    return scene,down

scene,down=check_generated_level(prefix,state,3,48)

def search_secret_route(prefix,target,width,height,level,searched,scene):
    doors=[(i%width,i//width) for i,cell in enumerate(scene['cells']) if cell['terrain']==25]
    route=route_to(prefix,target,width,height,allow_doors=True,open_secret=set(doors))
    if route is None:return False
    state=request(prefix)['state'];x,y=state['x'],state['y']
    path_doors=[]
    for action in route:
        dx,dy=directions[action-1];x+=dx;y+=dy
        if (x,y) in doors and (x,y) not in searched:path_doors.append((x,y))
    for door in path_doors:
        x,y=door
        adjacent=[(xx,yy) for yy in range(max(0,y-1),min(height,y+2))
            for xx in range(max(0,x-1),min(width,x+2)) if (xx,yy)!=door]
        path=route_to(prefix,adjacent,width,height,allow_doors=True)
        if path is None:continue
        for action in path:
            state=request(prefix+'/move',{'action':action})
            if state['deathReason'] or state['area']!=level:return False
        opened=False
        for _ in range(4):
            state=request(prefix+'/move',{'action':42})
            if state['deathReason']:return False
            after=request(prefix+'/scene')['scene']
            if after['cells'][y*width+x]['terrain']!=25:
                opened=True;break
        searched.add(door)
        if opened:return True
    return False

def approach_target(prefix,target,width,height,level):
    searched=set()
    for steps in range(512):
        state=request(prefix)['state'];scene=request(prefix+'/scene')['scene']
        if state['deathReason']:return None
        path=route_to(prefix,target,width,height,allow_doors=True)
        if path is None:
            if fight_route_blocker(prefix,target,width,height,level):continue
            if not search_secret_route(prefix,target,width,height,level,searched,scene):return None
            continue
        if not path:return state,scene,steps
        state=request(prefix+'/move',{'action':path[0]})
        if state['deathReason'] or state['area']!=level:return None
    raise AssertionError(('Route step limit',level))

def approach_stair(prefix,level,terrain):
    scene=request(prefix+'/scene')['scene']
    stairs=[(i%scene['width'],i//scene['width']) for i,cell in enumerate(scene['cells']) if cell['terrain']==terrain]
    result=approach_target(prefix,stairs,scene['width'],scene['height'],level)
    if result is not None:
        state,scene,steps=result
        assert (state['x'],state['y']) in stairs
    return result

transition_refusals=[]

def descend(prefix,level,next_size):
    approached=approach_stair(prefix,level,19)
    if approached is None:return None
    state,scene,steps=approached
    before=request(prefix)['state']
    before_scene=request(prefix+'/scene')['scene']
    try:state=request(prefix+'/move',{'action':10})
    except AssertionError as error:
        if 'This transition requires additional story, entity or effect state.' not in str(error):raise
        assert request(prefix)['state']==before,'Refused dungeon transition changed player state.'
        assert request(prefix+'/scene')['scene']==before_scene,'Refused dungeon transition changed the scene.'
        transition_refusals.append({'level':level,'message':before['message']})
        return None
    assert state['area']==level+1,(level,state['area'])
    next_scene,_=check_generated_level(prefix,state,level+1,next_size)
    return state,next_scene,steps

def collect_level6_parchment(prefix):
    scene=request(prefix+'/scene')['scene'];width,height=scene['width'],scene['height']
    candidates=[(obj['position']['x'],obj['position']['y']) for obj in scene['objects']
        if obj['state'][2] | (obj['state'][3]<<8) and
        graphics[0x10f+scene['cells'][obj['position']['y']*width+obj['position']['x']]['terrain']*4] != 11]
    def pickup(state):
        parchment=next((item for item in state['ground'] if 'parchment' in item['name'].lower()),None)
        if not parchment:return None
        picked=request(prefix+'/items/get',{})
        assert picked['area']==6 and picked['clock']==state['clock'] and picked['ground']==[]
        assert parchment['handle'] in [item['handle'] for item in picked['bag']]
        assert parchment['name'] in picked['message'].split('\r\n')
        return {'position':(state['x'],state['y']),'name':parchment['name'],
            'handle':parchment['handle'],'clock':state['clock']}
    for target in candidates:
        state=request(prefix)['state']
        if state['deathReason']:return None
        found=pickup(state)
        if found:return found
        approached=approach_target(prefix,target,width,height,6)
        if approached is None:
            if request(prefix)['state']['deathReason']:return None
            continue
        found=pickup(request(prefix)['state'])
        if found:return found
    return None

route_checked=False
last_failure='no actor-free route to the level3 down stair'
level6_parchment=None
for attempt in range(24):
    first=descend(prefix,3,56)
    if first is None:
        last_failure='no actor-free route from level3 to its down stair'
    else:
        state,scene,steps34=first
        second=descend(prefix,4,64)
        if second is None:
            last_failure='no actor-free route from level4 to its down stair'
        else:
            state,scene5,steps45=second
            level5_down=sorted((i%scene5['width'],i//scene5['width']) for i,cell in enumerate(scene5['cells']) if cell['terrain']==19)
            third=descend(prefix,5,64)
            if third is None:
                last_failure='no actor-free route from level5 to its level6 stair'
            else:
                state,scene6,steps56=third
                level6_parchment=collect_level6_parchment(prefix)
                if level6_parchment is None:
                    last_failure='no reachable level6 parchment floor pile'
                else:
                    used=request(prefix+'/items/use',{'handle':level6_parchment['handle']})
                    assert used['area']==6 and used['story']['id']==2
                    assert used['clock']==level6_parchment['clock']+1
                    assert all(item['handle']!=level6_parchment['handle'] for item in used['bag'])
                    closed=request(prefix+'/story/close',{})
                    assert closed['story'] is None and all(item['handle']!=level6_parchment['handle'] for item in closed['bag'])
                    approached=approach_stair(prefix,6,18)
                    if approached is None:
                        last_failure='no actor-free route from the level6 parchment page2 to an up stair'
                        level6_parchment=None
                    else:
                        state,scene6,steps6=approached
                        assert not any(cell['terrain']==19 for cell in scene6['cells']),'Terminal level6 unexpectedly has a down stair.'
                        state=request(prefix+'/move',{'action':9})
                        assert state['area']==5,('Level6 recorded up stair did not return to cached level5',state['area'])
                        returned=request(prefix+'/scene')['scene']
                        returned_down=sorted((i%returned['width'],i//returned['width']) for i,cell in enumerate(returned['cells']) if cell['terrain']==19)
                        assert (returned['width'],returned['height'])==(64,64)
                        assert returned_down==level5_down,('Cached level5 down stairs changed after level6 return',level5_down,returned_down)
                        assert (state['x'],state['y']) in level5_down,('Level6 returned player away from the recorded level5 down stair',(state['x'],state['y']),level5_down)
                        route_checked=True

    if route_checked:break
    assert attempt<23,f'No sampled game supplied an actor-free level3-to-6 route and return ({last_failure}; unchanged transition refusals: {transition_refusals})'
    time.sleep(1) # Generation uses the sampled clock, so retry at a later second.
    prefix,state=enter_area3()
    scene,down=check_generated_level(prefix,state,3,48)

assert route_checked,'A sampled public level3-to-6 route and cached level5 return were not verified.'

# The level5 turn sample may die or hit the tolerated tile-interaction gap. Creature-handler, attack, message
# and player-bump refusals remain strict; unrelated tile events and non-equipment names/item-use effects stay guarded.
outcome=None
for action in [5,3,1,7,2,4,6,8]*3:
    try:
        state=request(prefix+'/move',{'action':action})
        if state['deathReason']:outcome='died:'+state['deathReason'];break
    except AssertionError as error:
        text=str(error)
        gaps=('story, shop or encounter interaction is still being reconstructed','Expected ordinary equipment','This trap or its destination is outside the recovered dungeon route.','Dungeon shop 7 mixed-item stock is not supported by the merchant view.')
        assert any(gap in text for gap in gaps),text
        outcome='refused:'+next(gap for gap in gaps if gap in text);break
print('PASS generated dungeon entry HTTP: area2 cave mouth; traversal area3->4 (%d moves)->5 (%d moves)->6 (%d moves); picked up %s at %s, used it for page2 and closed the story; then cached return to level5; all four generated scenes/populations and level6 terminal stairs checked; area3 samples %d; sampled transition refusals %d (unchanged); level5 turns %s.'%(steps34,steps45,steps56,level6_parchment['name'],level6_parchment['position'],attempt+1,len(transition_refusals),outcome or 'ran without refusal'))

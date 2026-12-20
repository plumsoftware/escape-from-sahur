"""Offline design-data validation. No Unity project required."""
from pathlib import Path
from itertools import product
from collections import deque
import json,csv,xml.etree.ElementTree as ET
root=Path(__file__).resolve().parent
def read(name):return json.loads((root/'data'/(name+'.json')).read_text(encoding='utf8'))
def check(ok,why):
    if not ok: raise ValueError(why)
d=read('layout')
adj={r:set() for r in d['rooms']}
for edge in d['edges']:
    a,b=edge.split(':')
    check(a!=b and b not in adj[a],edge)
    adj[a].add(b)
    adj[b].add(a)
check(len(adj)==18 and len(d['edges'])==23,'graph size')
check(set(d['hides'])<=adj.keys(),'hides')
def distance(src):
    q=deque([src]);cost={src:0}
    while q:
        a=q.popleft()
        for b in adj[a]:
            if b not in cost:
                cost[b]=cost[a]+1
                q.append(b)
    return cost
paths={a:distance(a) for a in adj}
check(all(len(p)==18 for p in paths.values()),'connectivity')
def walk(stops):
    return sum(paths[a][b] for a,b in zip(stops,stops[1:]))
s=d['sites']
count=0
for places in product(*d['spawns'].values()):
    if len(set(places))!=4:continue
    items=dict(zip(d['spawns'],places))
    # Carry one part at a time, install at its site. Waits occur at the site.
    walk(['U1',items['fuse'],s['panel'],items['coil'],s['radio'],s['clue'],s['radio'],s['dock']])
    walk(['U1',items['handle'],s['pump'],items['wrench'],s['lock']])
    count+=1
check(count>0,'no valid assignments')
m=read('modes')
check([p['id'] for p in m]==['ghost','easy','normal','hard','nightmare'],'mode order')
check([p['glass'] for p in m]==[False]*3+[True]*2,'enemy flags')
for name,n in [('cues',93),('clips',33),('achievements',22)]:
    with (root/'data'/(name+'.csv')).open(encoding='utf8') as f:rows=list(csv.DictReader(f))
    size=2 if name=='clips' else 1
    check(len(rows)==len({tuple(list(r.values())[:size]) for r in rows})==n,name)
    if name=='clips':
        for r in rows:
            if r['markersSec']:
                check(all(0<=float(v)<=float(r['seconds']) for v in r['markersSec'].split('+')),r)
    print(name,n)
ET.parse(root/'map.svg')
print('OK: 18 rooms, 23 links, 5 modes, both abstract routes for',count,'unique assignments. Geometry, timing and AI require Unity.')

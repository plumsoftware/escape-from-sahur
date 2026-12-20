using System.Collections.Generic;
using UnityEngine;

namespace EscapeFromSahur
{
    // Each side of a portal belongs to exactly one room. Crossing adds a separate cost.
    internal sealed class AcousticMap
    {
        readonly Dictionary<string,Vector3> centers=new();
        readonly List<(string room,Vector3 point,Target door)> nodes=new();
        readonly float[] cost;
        readonly bool[] visited;

        public AcousticMap(Catalog map,Target[] targets)
        {
            foreach(var r in map.rooms) centers[r.id]=new Vector3(r.center[0],r.center[1],r.center[2]);
            foreach(var edge in map.edges)
            {
                var ids=edge.Split(':');
                var a=centers[ids[0]];
                var b=centers[ids[1]];
                var door=System.Array.Find(targets,t=>t.kind=="door" && t.transform.parent.parent.name==edge);
                var mid=(a+b)*.5f;
                if(door)
                {
                    nodes.Add((ids[0],mid,door));
                    nodes.Add((ids[1],mid,door));
                }
                else
                {
                    float z=mid.z>6?.8f:-.8f;
                    nodes.Add((ids[0],a+new Vector3(-2.2f,0,z+(a.y>b.y?.725f:-.725f)),null));
                    nodes.Add((ids[1],b+new Vector3(-2.2f,0,z+(b.y>a.y?.725f:-.725f)),null));
                }
            }
            cost=new float[nodes.Count];
            visited=new bool[nodes.Count];
        }

        public string RoomAt(Vector3 p)
        {
            int x=Mathf.Clamp(Mathf.FloorToInt(p.x/8),0,2);
            return (p.y>1.7f?"U":p.y< -1.7f?"B":"G")+(x+(p.z>=6?1:4));
        }

        public float Distance(Vector3 from,Vector3 to,float limit)
        {
            var a=RoomAt(from);
            var b=RoomAt(to);
            from.y=centers[a].y;
            to.y=centers[b].y;
            if(a==b) return Vector3.Distance(from,to);
            for(int i=0;i<nodes.Count;i++)
            {
                visited[i]=false;
                cost[i]=nodes[i].room==a?Vector3.Distance(from,nodes[i].point):float.PositiveInfinity;
            }
            float best=float.PositiveInfinity;
            while(true)
            {
                int k=-1;
                for(int i=0;i<nodes.Count;i++)
                    if(!visited[i] && (k<0 || cost[i]<cost[k])) k=i;
                if(k<0 || cost[k]>limit || cost[k]>=best) return best;
                visited[k]=true;
                var n=nodes[k];
                if(n.room==b) best=Mathf.Min(best,cost[k]+Vector3.Distance(n.point,to));
                for(int j=0;j<nodes.Count;j++)
                {
                    if(visited[j]) continue;
                    float extra=0;
                    if(j==(k^1)) extra=n.door?(Mathf.Abs(n.door.angle)<10?4:0):3;
                    else if(nodes[j].room!=n.room) continue;
                    cost[j]=Mathf.Min(cost[j],cost[k]+extra+Vector3.Distance(n.point,nodes[j].point));
                }
            }
        }
    }
}

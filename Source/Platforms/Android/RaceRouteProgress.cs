using UnityEngine;

// Projects all racers onto ONE centreline, so lane radius and finish-line wrap cannot change the gap.
public sealed class RaceRouteProgress
{
    readonly Vector3[] points;readonly float[] distance;
    public float Length {get;}
    public RaceRouteProgress(Vector3[] path)
    {
        points=path;distance=new float[path.Length+1];
        for(int i=0;i<path.Length;i++)distance[i+1]=distance[i]+Vector3.Distance(path[i],path[(i+1)%path.Length]);
        Length=distance[^1];
    }
    public float Project(Vector3 position,int laps,bool crossed,ref int nearest)
    {
        int n=points.Length;float best=float.PositiveInfinity,along=0;int selected=0;
        // Local search normally; a crash/recovery can request one full reprojection.
        int begin=nearest<0?0:nearest-45,end=nearest<0?n:nearest+65;
        for(int pass=0;pass<2;pass++)
        {
            for(int j=begin;j<end;j++)
            {
                int i=(j%n+n)%n;Vector3 a=points[i],delta=points[(i+1)%n]-a;
                float t=Mathf.Clamp01(Vector3.Dot(position-a,delta)/Mathf.Max(.001f,delta.sqrMagnitude));
                float error=(position-a-delta*t).sqrMagnitude;
                if(error<best){best=error;selected=i;along=distance[i]+(distance[i+1]-distance[i])*t;}
            }
            if(best<400 || nearest<0)break;
            begin=0;end=n;
        }
        nearest=selected;
        // The start gate is authoritative for completed laps, not the nearest sample.
        if(!crossed)return along>Length*.5f?along-Length:along;
        return laps*Length+along;
    }
}

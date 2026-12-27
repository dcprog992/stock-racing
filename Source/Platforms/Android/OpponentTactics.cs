using UnityEngine;

public sealed partial class SpeedwayOpponent
{
    // One scan per driver and physics step. All decisions use this driver's
    // path coordinates, including when a neighbour is already in a bend.
    struct Nearby
    {
        public Rigidbody Body;
        public float Along, Lane, Speed, Drift;
        public bool Stopped, Queued;
    }
    readonly Nearby[] traffic=new Nearby[GameFlow.MaxRivals+1];
    int visible;
    float nextLapse;
    bool majorUsed;
    System.Random drivers;
    float Roll() => (float)drivers.NextDouble();
    float Range(float min,float max) => Mathf.Lerp(min,max,Roll());

    void SetDrivers()
    {
        // Effects and camera updates can consume Unity's global random stream.
        // Draw one race seed and isolate the driving decisions from them.
        drivers=new System.Random(Random.Range(0,int.MaxValue));
        foreach(var r in rivals)
        {
            // Different braking points and confidence in traffic, without
            // changing the difficulty's power, tyre grip or speed limit.
            r.Boldness=Roll();
            r.Inside=Roll()<.65f;
            r.Pace=tuning.Speed*Range(.946f,1.004f);
            r.NextDecision=Time.fixedTime+Range(.15f,.5f);
            r.NextDefence=Time.fixedTime+3f;
        }
        majorUsed=false;
        nextLapse=Time.fixedTime+7+WaitForLapse();
    }

    // Clear only confirmed retirements after the scene has settled. Keep
    // the car as a real obstacle while the player is near or approaching.
    void ClearWreck(Rival r)
    {
        if(r.Body.linearVelocity.sqrMagnitude>1 || r.Body.angularVelocity.sqrMagnitude>.25f)
        {
            r.WreckTime=0;
            return;
        }
        r.WreckTime+=Time.fixedDeltaTime;
        if(r.WreckTime<18)return;
        Vector3 delta=r.Body.position-playerBody.position;
        if(delta.sqrMagnitude<120*120)return;
        if(Vector3.Dot(playerBody.transform.forward,delta)>0 && delta.sqrMagnitude<320*320)return;
        r.Vehicle.SetActive(false);
    }

    static void CheckRetirement(Rival r)
    {
        bool overturned=r.Vehicle.transform.up.y<.2f;
        var damage=r.Car.Damage;
        bool wrecked=damage && damage.Severity>.34f;
        r.Stranded=(overturned || wrecked) && r.Body.linearVelocity.sqrMagnitude<1 ?
                   r.Stranded+Time.fixedDeltaTime : 0;
        r.Retired=r.Car.DetachedWheelCount>0 || (damage && damage.Burning && damage.EngineHealth<.08f) ||
                  r.Stranded>(overturned?4:10);
    }

    float WaitForLapse()
    {
        // Use a single clock for the field. Ten-car races don't get ten
        // independent rolls every frame. A short race can be entirely clean.
        float mean=(shortOval?30:64)*Mathf.Lerp(1.7f,.80f,Mathf.Sqrt(rivals.Count/10f));
        return -Mathf.Log(Mathf.Max(.0001f,Roll()))*mean;
    }

    // Only a live race can produce a driver error. No scripted collisions,
    // wheel loss or retirement: the normal vehicle physics resolves the event.
    void ConsiderLapse()
    {
        if(Time.fixedTime<nextLapse || !raceManager || !raceManager.RacingActive)return;
        nextLapse=Time.fixedTime+.25f;
        int start=drivers.Next(rivals.Count);
        for(int i=0;i<rivals.Count;i++)
        {
            var r=rivals[(i+start)%rivals.Count];
            if(r.Finished || r.Retired || r.Recovering || r.Travelled<(shortOval?105:240) ||
               r.Vehicle.transform.up.y<.85f || Time.fixedTime<r.ErrorRecovery || r.Car.DetachedWheelCount!=0)continue;
            float speed=Vector3.Dot(r.Vehicle.transform.forward,r.Body.linearVelocity);
            if(speed<(shortOval?23:43))continue;
            float bend=Mathf.Abs(Curve(r,speed));
            bool inTurn=bend>(shortOval?.24f:.09f);
            bool chasing=r.PassLead || r.FollowTime>.55f && r.DraftTarget || r.Defending;
            if(!inTurn && !chasing)continue;
            bool misjudge=inTurn && (!chasing || Roll()<.62f);
            bool big=misjudge && !majorUsed && Roll()<Mathf.Lerp(.29f,.19f,tuning.Attack);
            r.MissTurn=misjudge;
            r.ErrorAmount=big?.977f:Range(.24f,.46f);
            r.ErrorEnd=Time.fixedTime+(big?Range(1.48f,1.90f):Range(.42f,.83f));
            r.ErrorRecovery=r.ErrorEnd+16;
            if(big)majorUsed=true;
            nextLapse=Time.fixedTime+14+WaitForLapse();
            return;
        }
    }

    static float Curve(Rival r,float speed)
    {
        Vector3 p=r.Path[r.Nearest];
        float step=Mathf.Max(10,speed*.62f);
        Vector3 a=Ahead(r.Path,r.Nearest,step),b=Ahead(r.Path,r.Nearest,2*step);
        return Vector3.Cross((a-p).normalized,(b-a).normalized).y;
    }

    static void RelativeToLine(Rival r,Vector3 position,out float along,out float lateral,out Vector3 tangent)
    {
        int nearest=r.Nearest,step=0;
        float best=float.PositiveInfinity;
        for(int j=-30;j<=75;j++)
        {
            int index=(r.Nearest+j+r.Path.Length)%r.Path.Length;
            Vector3 delta=position-r.Path[index];delta.y=0;
            if(delta.sqrMagnitude<best){best=delta.sqrMagnitude;nearest=index;step=j;}
        }
        tangent=Tangent(r.Path,nearest);
        along=step*2f+Vector3.Dot(position-r.Path[nearest],tangent)
              -Vector3.Dot(r.Body.position-r.Path[r.Nearest],tangent);
        lateral=Vector3.Dot(position-r.Path[nearest],Vector3.Cross(Vector3.up,tangent));
    }

    static Vector3 Tangent(Vector3[] path,int at)
    {
        var t=path[(at+1)%path.Length]-path[(at+path.Length-1)%path.Length];
        t.y=0;return t.normalized;
    }

    void Scan(Rival r,float speed)
    {
        visible=0;
        float reach=Mathf.Clamp(Mathf.Max(39+speed*1.14f,16+speed*speed/14),55,141);
        for(int i=-1;i<rivals.Count;i++)
        {
            var peer=i<0?null:rivals[i];
            if(peer==r || (peer!=null && !peer.Vehicle.activeInHierarchy))continue;
            var other=peer==null?playerBody:peer.Body;
            if((other.position-r.Body.position).sqrMagnitude>reach*reach)continue;
            RelativeToLine(r,other.position,out float z,out float x,out var direction);
            if(z< -36 || z>reach)continue;
            float drift=Vector3.Dot(other.linearVelocity,Vector3.Cross(Vector3.up,direction));
            // An announced manoeuvre matters before the actual lateral speed builds.
            if(peer!=null && peer.PassLead && Mathf.Abs(drift)<1.5f)
                drift=Mathf.Clamp(peer.PassWanted-peer.PassOffset+drift,-2.7f,2.7f);
            float forward=Vector3.Dot(other.linearVelocity,direction);
            traffic[visible++]=new Nearby{
                Body=other,Along=z,Lane=x,Speed=forward,Drift=Mathf.Clamp(drift,-4,4),
                Stopped=(peer!=null && peer.Retired) || (forward<3 && (r.Travelled>45 || Time.fixedTimeAsDouble-raceStarted>1.35 && forward<.9f)),
                Queued=peer!=null && !peer.Retired && peer.Travelled<10 && Time.fixedTimeAsDouble-raceStarted<9 && forward<4
            };
        }
    }

    bool ClearMove(float own,float to,float speed,Rigidbody passing,out float free)
    {
        free=70;
        for(int i=0;i<visible;i++)
        {
            var n=traffic[i];
            if(n.Body==passing)continue;
            // Another stationary car in the queue can wait while we pull out.
            if(speed<4 && n.Speed<2 && n.Along< -4.1f && Mathf.Abs(n.Lane-own)<1.9f)continue;
            if(speed<5 && n.Stopped && Mathf.Abs(n.Lane-own)>1.65f && (to-own)*(n.Lane-own)<0)continue;
            if(n.Stopped && n.Along>0 && Mathf.Abs(to-n.Lane)<2.7f && n.Along<12+speed*speed/14)return false;
            // Test the swept lane, not just the destination. Reject crossing a
            // faster car's nose or racing two abreast into the same empty slot.
            float future=n.Lane+n.Drift*.86f;
            if(Mathf.Max(own,to)+2.36f<Mathf.Min(n.Lane,future) ||
               Mathf.Min(own,to)-2.36f>Mathf.Max(n.Lane,future))continue;
            float end=n.Along+(n.Speed-speed)*1.25f;
            float closest=Mathf.Min(n.Along,end);
            if(closest<8f && Mathf.Max(n.Along,end)>-7.5f)return false;
            if(Mathf.Abs(to-future)<2.6f && closest>0)free=Mathf.Min(free,closest);
        }
        return true;
    }

    bool Road(Rival r,float offset,Vector3 shifted,float speed)
    {
        if(shortOval)return Mathf.Abs((r.GridLane-1)*3.75f+offset)<6.38f;
        if(!SafeCorridor(r.Body.position,shifted))return false;
        int ahead=(r.Nearest+Mathf.RoundToInt(Mathf.Max(10,speed*.53f)))%r.Path.Length;
        return ClearSurface(r.Path[ahead]+Vector3.Cross(Vector3.up,Tangent(r.Path,ahead))*offset,out _,out _);
    }

    bool ChooseSide(Rival r,Nearby leader,float own,float speed,Vector3 target,Vector3 right,float turn,out float selected)
    {
        float best=float.NegativeInfinity;
        selected=0;
        for(int side=-1;side<=1;side+=2)
        {
            float lane=leader.Lane+side*(shortOval?3.24f:3.38f);
            if(shortOval && leader.Stopped)lane=Mathf.Clamp(lane,-6.32f-(r.GridLane-1)*3.75f,6.32f-(r.GridLane-1)*3.75f);
            if(Mathf.Abs(lane-leader.Lane)<2.54f || Mathf.Abs(lane)>5.5f || Mathf.Abs(lane-own)>5.1f ||
               !ClearMove(own,lane,speed,leader.Body,out float free) ||
               !Road(r,lane,target+right*lane,speed))continue;
            float score=Mathf.Min(40,free)*.12f-.24f*Mathf.Abs(lane-own);
            if(side*turn>.06f)score+=r.Inside?1.5f:.42f;
            if(shortOval)score-=.20f*Mathf.Abs((r.GridLane-1)*3.75f+lane);
            score+=side==(r.Inside?-1:1)?.19f:0;
            if(score>best){best=score;selected=lane;}
        }
        return best>float.NegativeInfinity;
    }

    float PlanTraffic(Rival r,ref Vector3 target,float wanted)
    {
        var path=r.Path;
        Vector3 tangent=Tangent(path,r.Nearest);
        float speed=Mathf.Max(0,Vector3.Dot(r.Body.linearVelocity,tangent));
        float own=Vector3.Dot(r.Body.position-path[r.Nearest],Vector3.Cross(Vector3.up,tangent));
        float now=Time.fixedTime;
        r.BrakeRequest=0;
        Scan(r,speed);
        int obstacle=-1,tow=-1,challenge=-1,passing=-1;
        float gap=999,behind=999,towScore=0;
        float low=-5.5f,high=5.5f;
        bool overlap=false,pressure=false;
        float hazard=float.PositiveInfinity;
        for(int i=0;i<visible;i++)
        {
            var n=traffic[i];
            if(n.Body==r.PassLead)passing=i;
            float dx=n.Lane-own;
            float dz=n.Along;
            if(Mathf.Abs(dz)<6.4f && Mathf.Abs(dx)<5.4f)
            {
                if(Mathf.Abs(dx)>1.3f)
                {
                    overlap=true;
                    // Keep a car width for a rival already alongside, even if a
                    // quicker line opens on the far side of that car.
                    if(dx>0)high=Mathf.Min(high,n.Lane-2.48f);
                    else low=Mathf.Max(low,n.Lane+2.48f);
                }
            }
            // See a stopped car through a moving pack, even if the nearest
            // car on the same line has not started braking yet.
            if(n.Stopped && dz>0 && (Mathf.Abs(dx)<2.74f || Mathf.Abs(n.Lane-r.PassOffset)<2.74f))
                hazard=Mathf.Min(hazard,dz);
            if(!n.Stopped && dz>1 && dz<29 && Mathf.Abs(dx)<5.2f)pressure=true;
            if(dz< -8 && -dz<behind && dz> -24 && Mathf.Abs(dx)<2.35f && n.Speed>speed+.38f)
            {challenge=i;behind=-dz;}
            if(dz<=0 || !n.Stopped && dz>18+speed*1.12f)continue;
            float dt=Mathf.Clamp((dz-5)/Mathf.Max(speed-n.Speed,1),0,.55f);
            bool inLane=Mathf.Abs(dx)<2.18f || Mathf.Abs(dx+n.Drift*dt)<2.04f ||
                        n.Stopped && Mathf.Abs(dx)<2.62f;
            if(inLane)
            {
                if(dz<gap){obstacle=i;gap=dz;}
            }
            else if(speed>20 && dz>12 && dz<51 && Mathf.Abs(dx)<tuning.DraftReach+1.6f &&
                    Mathf.Abs(n.Lane)<4.4f && n.Speed>speed-3 && !n.Stopped)
            {
                float score=60-dz-Mathf.Abs(dx)*3;
                if(score>towScore){towScore=score;tow=i;}
            }
        }

        bool blocked=obstacle>=0;
        var lead=blocked?traffic[obstacle]:default;
        if(!blocked || r.DraftTarget!=lead.Body)
        {
            r.FollowTime=0;
            r.Push=false;
            r.DraftTarget=lead.Body;
        }
        if(blocked)r.FollowTime+=Time.fixedDeltaTime;
        float closing=speed-lead.Speed;
        // A disabled car takes priority over an overtake in progress.
        if(blocked && lead.Stopped && r.PassLead && lead.Body!=r.PassLead)
        {
            r.PassLead=null;
            r.NextDecision=now;
        }
        bool urgent=blocked && (lead.Stopped || closing>5 || gap<7 && closing>1);
        bool stuckBehind=blocked && lead.Speed<3 && gap<16 && r.FollowTime>1.25f;
        bool early=r.Travelled<(shortOval?42:78);
        // A pile-up can leave a car too close to steer out. Back away
        // only with space behind, then re-evaluate both sides of the wreck.
        bool trapped=stuckBehind && gap<8.2f && r.Travelled>45 && r.Body.linearVelocity.sqrMagnitude<.49f;
        r.JamTime=trapped && !r.Recovering?r.JamTime+Time.fixedDeltaTime:0;
        if(r.JamTime>1.3f || r.Recovering)
        {
            float room=20;
            for(int i=0;i<visible;i++)
            {
                var n=traffic[i];
                if(n.Along>=0 || Mathf.Abs(n.Lane-own)>2.6f)continue;
                room=Mathf.Min(room,-n.Along-Mathf.Max(0,n.Speed)*.9f);
            }
            if(r.Recovering && room<6.2f)r.RecoveryTime=0;
            if(!r.Recovering && room>8.5f)
            {
                r.Recovering=true;
                r.RecoveryTime=1.85f;
                r.PassLead=null;
                r.FollowTime=0;
            }
        }
        bool committed=r.PassLead;
        if(committed && (passing<0 || traffic[passing].Along< -8.5f || !traffic[passing].Stopped && traffic[passing].Along>57 ||
           now>=r.PassUntil && traffic[passing].Along>6.5f && !urgent || r.Finished))
        {
            r.PassLead=null;
            r.NextDecision=now+.28f;
        }
        if(r.Defending && (now>=r.HoldUntil || urgent || r.Finished))r.Defending=false;
        bool decision=now>=r.NextDecision;
        if(decision)
        {
            float turn=Curve(r,speed);
            float attack=Mathf.Clamp01(.14f+.61f*tuning.Attack+.25f*r.Boldness);
            r.NextDecision=now+Mathf.Lerp(.30f,.14f,attack);
            // If the car ahead moves over or the road narrows, give up the
            // attempt before overlap. Never steer through the defending car.
            if(r.PassLead && !overlap && traffic[passing].Along>6.4f &&
              (Mathf.Abs(traffic[passing].Lane-r.PassWanted)<2.28f ||
                !Road(r,r.PassWanted,target+Vector3.Cross(Vector3.up,tangent)*r.PassWanted,speed)))
                r.PassLead=null;
            if(!r.PassLead && !r.Defending)
            {
                float to=0;
                var right=Vector3.Cross(Vector3.up,tangent);
                bool late=r.Laps==targetLaps-1 && r.CrossedStart;
                bool charged=r.Car.PackEffects && r.Car.PackEffects.SlingReady;
                float patience=Mathf.Lerp(2.6f,.68f,attack)*(late?.70f:1);
                bool ready=urgent || charged || r.FollowTime>patience || closing>tuning.PassClosing;
                bool eligible=!lead.Queued && (!early || stuckBehind || closing>7 || lead.Stopped) && !r.Finished && !r.Recovering;
                bool straight=Mathf.Abs(turn)<.045f;
                bool aligned=blocked && Mathf.Abs(own-lead.Lane)<.46f &&
                            Vector3.Dot(r.Vehicle.transform.forward,lead.Body.transform.forward)>.99f;
                r.Push=eligible && !ready && aligned && straight && lead.Speed>32 && gap<12 &&
                       closing<2.6f && r.Boldness>.59f && tuning.Attack>.38f &&
                       r.Car.PackEffects && r.Car.PackEffects.CanBump && lead.Body.TryGetComponent<PackRaceContact>(out var partner) && partner.CanBump;
                if(eligible && blocked && ready && (lead.Stopped || gap<Mathf.Max(23,speed*.62f+closing*1.5f)) &&
                   ChooseSide(r,lead,own,speed,target,right,turn,out float candidate))
                {
                    r.PassLead=lead.Body;
                    r.PassUntil=now+Mathf.Lerp(4.5f,7,attack);
                    r.Push=false;
                    to=candidate;
                }
                else if(eligible && !overlap && !urgent && !blocked && challenge>=0 && now>=r.NextDefence && speed>18)
                {
                    // One early defensive move, then hold the line. Never react
                    // to the attacker's direction once the approach is close.
                    float side=Mathf.Abs(turn)>.045f?Mathf.Sign(turn):(r.Inside?-1:1);
                    float guard=Mathf.Clamp(own+side*Mathf.Lerp(.92f,1.66f,attack),-4.1f,4.1f);
                    r.NextDefence=now+5;
                    if(ClearMove(own,guard,speed,null,out _) && Road(r,guard,target+right*guard,speed))
                    {
                        r.Defending=true;
                        r.HoldUntil=now+1.85f;
                        to=guard;
                    }
                }
                else if(eligible && !overlap && !urgent && !blocked && tow>=0 && speed>23)
                {
                    var ahead=traffic[tow];
                    if(ClearMove(own,ahead.Lane,speed,ahead.Body,out _) && Road(r,ahead.Lane,target+right*ahead.Lane,speed))
                        to=ahead.Lane;
                }
                else if(eligible && blocked && !urgent && !overlap && lead.Speed>18 &&
                        Mathf.Abs(lead.Lane)<4.1f && Road(r,lead.Lane,target+right*lead.Lane,speed))
                    to=lead.Lane;
                else if(eligible && shortOval && !blocked && !overlap && !urgent && Mathf.Abs(turn)>.1f)
                {
                    // With room to spare, shorten the arc towards the apex.
                    // Give up this line as soon as the inside is occupied.
                    float room=Mathf.Max(0,6+(r.GridLane-1)*3.75f);
                    to=-Mathf.Min(room,r.Inside?2.45f:1.15f);
                }
                // Don't cut back through an overlapping car or sweep across a
                // faster car closing from behind on the original line.
                if(!r.PassLead && Mathf.Abs(to-own)>.35f && r.Travelled>60 &&
                   !ClearMove(own,to,speed,blocked?lead.Body:null,out _))
                    to=r.PassOffset;
                r.PassWanted=to;
            }
        }

        float desired=r.PassWanted;
        if(low<=high)desired=Mathf.Clamp(desired,low,high);
        else desired=own;
        if(shortOval)
        {
            float home=(r.GridLane-1)*3.75f;
            desired=Mathf.Clamp(desired,-6.32f-home,6.32f-home);
        }
        float rate=Mathf.Lerp(2.55f,4.05f,tuning.Attack);
        if(urgent)rate=Mathf.Max(rate,4.2f);
        r.PassOffset=Mathf.MoveTowards(r.PassOffset,desired,rate*Time.fixedDeltaTime);
        int aim=(r.Nearest+Mathf.RoundToInt((target-r.Body.position).magnitude*.5f))%path.Length;
        target+=Vector3.Cross(Vector3.up,Tangent(path,aim))*r.PassOffset;
        if(!r.PassLead)
            target+=r.EntryOffset*(1f-Mathf.SmoothStep(0f,1f,r.Travelled/(shortOval?65f:320f)));

        // Press harder when there is a clear run alongside a car in reach.
        // Set a speed goal only. The drivetrain and grip still limit the car.
        if(!r.Finished && !blocked && (pressure || r.PassLead))
            wanted+=Mathf.Lerp(.65f,1.95f,tuning.Attack)*(r.PassLead?1.18f:.74f);
        if(shortOval && difficulty==RaceDifficulty.Level.Hardcore)
        {
            // Limit the combined draft and overtaking demand after choosing a line.
            // A driver passing on the inside has less turn radius than in the home lane.
            float bend=Mathf.InverseLerp(RivetOval.Straight*.5f-18f,RivetOval.Straight*.5f+5f,Mathf.Abs(path[r.Nearest].x));
            float radius=RivetOval.Radius+(r.GridLane-1)*3.75f;
            float line=Mathf.Sqrt(1f+Mathf.Clamp(r.PassOffset,-6,6)/radius);
            float margin=overlap || urgent ? .983f : 1.024f;
            float corner=r.SpeedPlan[r.Nearest]*r.Pace;
            wanted=Mathf.Min(wanted,corner*Mathf.Lerp(1.16f,line*margin,bend));
        }
        if(!shortOval)
        {
            // Reserve cornering grip for a lane change. Do not stack a draft,
            // an attack and the pace boost on top of the maximum entry speed.
            float corner=r.SpeedPlan[r.Nearest]*tuning.Speed;
            wanted=Mathf.Min(wanted,Mathf.Min(94,corner*1.028f+1.15f));
        }
        if(hazard<float.PositiveInfinity && speed>5)
        {
            float limit=Mathf.Sqrt(14f*Mathf.Max(0,hazard-8.5f));
            if(speed>limit)r.BrakeRequest=Mathf.Clamp01((speed-limit)*.48f);
            wanted=Mathf.Min(wanted,limit);
        }
        if(blocked)
        {
            bool pushing=r.Push && !r.PassLead && !urgent && gap<14 && Mathf.Abs(lead.Lane-own)<.52f;
            float safe=6.9f+speed*tuning.Headway;
            if(speed>20 && lead.Speed>19 && closing<5)safe=Mathf.Lerp(12f,7.3f,Mathf.Sqrt(tuning.Attack));
            if(r.PassLead==lead.Body && gap>6.7f && closing<3)safe=6.55f;
            if(pushing)safe=4.5f;
            // A stopped car is an obstacle, not a pace car. Reduce lookahead
            // when crawling around it so steering is available before the nose.
            if(stuckBehind && !lead.Queued && r.PassLead==lead.Body && speed<5.2f && gap>4.85f)
            {
                target=r.Body.position+tangent*Mathf.Clamp(gap-5.8f,2.55f,4.2f)+
                       Vector3.Cross(Vector3.up,tangent)*(desired-own);
                return Mathf.Min(wanted,3.8f);
            }
            // Leave room to steer around a non-starter. The next car waits
            // instead of trying to pass a whole stationary queue at once.
            if(lead.Queued || (lead.Speed<2 && early && !r.PassLead))safe=Mathf.Max(safe,9.8f);
            float approach=pushing?Mathf.Clamp((gap-safe)*.45f,1,2.5f):(gap-safe)*.69f;
            wanted=Mathf.Min(wanted,Mathf.Max(0,lead.Speed+approach));
            if(closing>2 && gap-4.9f<closing*.92f)
                r.BrakeRequest=Mathf.Max(r.BrakeRequest,Mathf.Clamp01((closing*.92f-gap+4.9f)*.38f));
        }
        return wanted;
    }
}


using UnityEngine;
namespace CNRModManager {
    // Independent, unscaled-time motion model. Geode cancels a pressed child after 10 logical
    // units and stops its momentum on a new touch; actual decay is in the game's native layer.
    internal sealed class GeodeScroll {
        internal float Velocity, Stretch, Max;
        float last;
        internal void Reset(){Velocity=Stretch=0;}
        internal void Begin(float now){Reset();last=now;}
        internal float Drag(float position,float delta,float now){
            float dt=Mathf.Clamp(now-last,.008f,.08f);last=now;
            float goal=position+delta;
            float clamped=Mathf.Clamp(goal,0,Max);
            float excess=goal-clamped;
            if(Mathf.Abs(excess)>.01f){Stretch=Mathf.Clamp(Stretch+excess*.30f,-22,22);Velocity=0;}
            else{Stretch*=Mathf.Exp(-18*dt);float rate=Mathf.Clamp(delta/dt,-1800,1800);Velocity=Mathf.Lerp(Velocity,rate,1-Mathf.Exp(-26*dt));}
            return clamped;
        }
        internal void Release(float now){if(now-last>.10f)Velocity=0;}
        internal float Step(float position,float dt){
            dt=Mathf.Clamp(dt,0,.05f);
            float decay=Mathf.Exp(-7.5f*dt);
            float goal=position+Velocity*(1-decay)/7.5f;
            Velocity*=decay;
            float p=Mathf.Clamp(goal,0,Max);
            if(p!=goal){Stretch=Mathf.Clamp(Stretch+(goal-p)*.24f,-22,22);Velocity=0;}
            if(Mathf.Abs(Velocity)<3)Velocity=0;
            Stretch*=Mathf.Exp(-16*dt);if(Mathf.Abs(Stretch)<.1f)Stretch=0;
            return p;
        }
    }
}

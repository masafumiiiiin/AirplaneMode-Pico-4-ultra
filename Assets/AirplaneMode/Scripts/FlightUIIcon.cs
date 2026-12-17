using UnityEngine;
using UnityEngine.UI;
namespace AirplaneMode.Flights
{
    public enum FlightIconKind
    {
        Clock, Globe, Plane, Percent, Morning, Afternoon, Night, Dawn, Refresh, Confirm,
        Aiming, Application, Chart, Close, Delete, Destination, Distance, Down,
        Duration, Flight, Higher, Hourglass, Left, Local, Lower, Minus,
        Music, Play, Plus, Right, Setting, Stop, Tea, Ticket,
        Up, User, Windows, GlobeOutline, Timeframe
    }
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class FlightUIIcon : MaskableGraphic
    {
        public FlightIconKind kind;
        string IconName => kind switch {
            FlightIconKind.Clock=>"time",FlightIconKind.Globe=>"earth",FlightIconKind.Plane=>"airplane",
            FlightIconKind.Percent=>"percentage",FlightIconKind.Morning=>"sunrise",FlightIconKind.Afternoon=>"sun",
            FlightIconKind.Night=>"moon",FlightIconKind.Dawn=>"sunrise",FlightIconKind.Confirm=>"check",
            FlightIconKind.GlobeOutline=>"globe",_=>kind.ToString().ToLowerInvariant()};
        public override Texture mainTexture => AirplaneMode.UI.IconParkImages.Texture(IconName) ?? base.mainTexture;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            if(AirplaneMode.UI.IconParkImages.Populate(vh,rectTransform.rect,color,IconName))return;
            vh.Clear();float radius=Mathf.Min(rectTransform.rect.width,rectTransform.rect.height)*.42f;
            if(kind==FlightIconKind.Confirm)
            {
                Line(vh,new Vector2(-radius*.8f,0),new Vector2(-radius*.2f,-radius*.6f),2f);
                Line(vh,new Vector2(-radius*.2f,-radius*.6f),new Vector2(radius*.85f,radius*.7f),2f);
            }
            else if(kind==FlightIconKind.Refresh)
            {
                // Clockwise open arc and a solid arrowhead: no font fallback required.
                float end=35*Mathf.Deg2Rad;
                for(int i=0;i<42;i++){float a=(325-i*290f/42)*Mathf.Deg2Rad,b=(325-(i+1)*290f/42)*Mathf.Deg2Rad;Line(vh,new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius*.82f,new Vector2(Mathf.Cos(b),Mathf.Sin(b))*radius*.82f,1.8f);}
                var tip=new Vector2(Mathf.Cos(end),Mathf.Sin(end))*radius*.82f;
                var direction=new Vector2(Mathf.Sin(end),-Mathf.Cos(end));var side=new Vector2(-direction.y,direction.x);
                Triangle(vh,tip+direction*radius*.16f,tip-direction*radius*.34f+side*radius*.27f,tip-direction*radius*.34f-side*radius*.27f);
            }
            else if(kind==FlightIconKind.Morning||kind==FlightIconKind.Afternoon||kind==FlightIconKind.Night||kind==FlightIconKind.Dawn)
            {
                bool day=kind==FlightIconKind.Morning||kind==FlightIconKind.Afternoon;
                if(day){
                    for(int i=0;i<40;i++){float a=i*Mathf.PI/20,b=(i+1)*Mathf.PI/20;Vector2 p=new(Mathf.Cos(a)*radius*.48f,Mathf.Sin(a)*radius*.48f);Vector2 q=new(Mathf.Cos(b)*radius*.48f,Mathf.Sin(b)*radius*.48f);if(kind==FlightIconKind.Afternoon||p.y>=0)Line(vh,p,q,1.25f);}
                    for(int i=0;i<8;i++){float a=i*Mathf.PI/4;var d=new Vector2(Mathf.Cos(a),Mathf.Sin(a));if(kind==FlightIconKind.Afternoon||d.y>0)Line(vh,d*radius*.7f,d*radius,1.25f);}
                }else{
                    Vector2 center=new(-radius*.1f,0);for(int i=0;i<28;i++){float a=(60+i*240f/28)*Mathf.Deg2Rad,b=(60+(i+1)*240f/28)*Mathf.Deg2Rad;Line(vh,center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius*.75f,center+new Vector2(Mathf.Cos(b),Mathf.Sin(b))*radius*.75f,1.4f);}
                    Line(vh,new Vector2(radius*.55f,radius*.35f),new Vector2(radius*.55f,radius*.85f),1.2f);Line(vh,new Vector2(radius*.3f,radius*.6f),new Vector2(radius*.8f,radius*.6f),1.2f);
                }
                if(kind==FlightIconKind.Morning||kind==FlightIconKind.Dawn)Line(vh,new Vector2(-radius,-radius*.25f),new Vector2(radius,-radius*.25f),1.4f);
            }
            else if(kind==FlightIconKind.Percent)
            {
                Line(vh,new Vector2(-radius*.65f,-radius*.8f),new Vector2(radius*.65f,radius*.8f),1.6f);
                foreach(var center in new[]{new Vector2(-radius*.45f,radius*.45f),new Vector2(radius*.45f,-radius*.45f)})
                    for(int i=0;i<32;i++){float a=i*Mathf.PI/16,b=(i+1)*Mathf.PI/16;Line(vh,center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius*.23f,center+new Vector2(Mathf.Cos(b),Mathf.Sin(b))*radius*.23f,1.6f);}
            }
            else if(kind==FlightIconKind.Plane)
            {
                Vector2[] p={new(0,radius),new(radius*.18f,radius*.25f),new(radius, -radius*.25f),new(radius,-radius*.45f),new(radius*.18f,-radius*.15f),new(radius*.18f,-radius*.65f),new(radius*.5f,-radius),new(0,-radius*.85f),new(-radius*.5f,-radius),new(-radius*.18f,-radius*.65f),new(-radius*.18f,-radius*.15f),new(-radius,-radius*.45f),new(-radius,-radius*.25f),new(-radius*.18f,radius*.25f)};
                for(int i=0;i<p.Length;i++)Triangle(vh,Vector2.zero,p[i],p[(i+1)%p.Length]);
            }
            else
            {
                for(int i=0;i<48;i++){float a=i*Mathf.PI/24,b=(i+1)*Mathf.PI/24;Line(vh,new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius,new Vector2(Mathf.Cos(b),Mathf.Sin(b))*radius,1.6f);}
                if(kind==FlightIconKind.Clock){Line(vh,Vector2.zero,new Vector2(0,radius*.65f),1.6f);Line(vh,Vector2.zero,new Vector2(radius*.5f,-radius*.15f),1.6f);}
                else{Line(vh,new Vector2(-radius,0),new Vector2(radius,0),1.4f);Line(vh,new Vector2(0,-radius),new Vector2(0,radius),1.4f);
                    for(int i=0;i<48;i++){float a=i*Mathf.PI/24,b=(i+1)*Mathf.PI/24;Line(vh,new Vector2(Mathf.Cos(a)*.5f,Mathf.Sin(a))*radius,new Vector2(Mathf.Cos(b)*.5f,Mathf.Sin(b))*radius,1.2f);}}
            }
        }
        void Triangle(VertexHelper vh,Vector2 a,Vector2 b,Vector2 c){int n=vh.currentVertCount;vh.AddVert(a,color,Vector2.zero);vh.AddVert(b,color,Vector2.zero);vh.AddVert(c,color,Vector2.zero);vh.AddTriangle(n,n+1,n+2);}
        void Line(VertexHelper vh,Vector2 a,Vector2 b,float width){var n=(b-a).normalized;var p=new Vector2(-n.y,n.x)*width*.5f;Triangle(vh,a-p,a+p,b+p);Triangle(vh,a-p,b+p,b-p);}
    }
}

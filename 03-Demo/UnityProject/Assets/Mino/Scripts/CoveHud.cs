using UnityEngine;

namespace MinoIsland
{
    // UI and hit testing use exactly the same geometry. All screen coordinates originate at the top left.
    public sealed partial class MinoGame
    {
        enum Hit
        {
            None, Piece0, Piece1, Piece2, Piece3, Otter, Red, Green, Site0, Site1, Site2,
            Next, Stick, Bridge, Visit, Change, Album, Settings, Audio, Reset, Close, Confirm
        }
        static bool IsPiece(Hit h) => h >= Hit.Piece0 && h <= Hit.Piece3;

        static readonly Color Ink = new Color(.082f,.217f,.257f), Deep = new Color(.047f,.31f,.35f),
            Milk = new Color(1,.985f,.9f), Gold = new Color(1,.79f,.24f), Leaf = new Color(.13f,.55f,.4f),
            Coral = new Color(.87f,.295f,.26f), Shade = new Color(.04f,.19f,.21f,.22f);
        readonly Color[] sparks = { Gold, Milk, Coral, new Color(.35f,1,.71f) };
        float unit = 1, lastBurst = -5;
        Vector3 burstCenter;
        GUIStyle label;
        readonly GUIContent content = new GUIContent();

        void Burst(Vector3 point) { lastBurst = Time.time; burstCenter = point; }
        float PixelScale => Screen.height/(view.orthographicSize*2);
        static Rect Box(Vector2 center, float w, float h) => new Rect(center.x-w*.5f,center.y-h*.5f,w,h);

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || game == null || art == null) return;
            if (label == null)
            {
                label = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Clip,
                    padding = new RectOffset(), margin = new RectOffset(), wordWrap = false };
            }
            LayoutHud(true,Vector2.zero,-1);
        }
        Hit HitAt(Vector2 p,int omit=-1) => LayoutHud(false,p,omit);

        static void Shape(Rect rect, Color color,float radius=1000)
        {
            GUI.DrawTexture(rect,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,
                            Mathf.Min(radius,Mathf.Min(rect.width,rect.height)*.5f));
        }
        static void Dot(Vector2 pos,float radius,Color color) => Shape(Box(pos,2*radius,2*radius),color);
        void Text(Rect rect,string text,float fontSize,Color color)
        {
            label.normal.textColor = color;
            label.fontSize = Mathf.Max(8,Mathf.RoundToInt(unit*fontSize));
            content.text = text;
            float width = label.CalcSize(content).x;
            if (width > rect.width-12*unit)
                label.fontSize = Mathf.Max(8,Mathf.FloorToInt(label.fontSize*(rect.width-12*unit)/width));
            GUI.Label(rect,content,label);
        }
        void Card(Rect rect, Color color, float radius=32)
        {
            var shadow = rect;
            shadow.y += 4*unit;
            Shape(shadow,Shade,radius*unit);
            Shape(rect,color,radius*unit);
        }
        static void Stroke(Vector2 a,Vector2 b,float thickness,Color color)
        {
            Matrix4x4 old = GUI.matrix;
            Vector2 v = b-a;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(v.y,v.x)*Mathf.Rad2Deg,a);
            Shape(new Rect(a.x-thickness*.5f,a.y-thickness*.5f,v.magnitude+thickness,thickness),color);
            GUI.matrix = old;
        }

        void Stamp(Vector2 c,float r,int id,bool earned)
        {
            Dot(c,r,earned ? (id == 0 ? Gold : Leaf) : new Color(.78f,.84f,.8f));
            if (!earned) { Dot(c,r*.64f,Milk); Dot(c,r*.45f,new Color(.87f,.91f,.87f)); return; }
            if (id == 0)
            {
                Color fur = new Color(.55f,.29f,.15f);
                for (int i = -1; i <= 1; i+=2) Dot(c+new Vector2(i*.52f,-.4f)*r,.23f*r,fur);
                Shape(Box(c,1.48f*r,1.23f*r),fur);
                for (int i = -1; i <= 1; i+=2)
                {
                    Dot(c+new Vector2(i*.31f,-.14f)*r,.105f*r,Ink);
                    Dot(c+new Vector2(i*.17f,.21f)*r,.22f*r,Milk);
                }
                Dot(c+Vector2.down*.105f*r,.13f*r,Ink);
            }
            else
            {
                for (int i=0; i<6; i++)
                    Dot(c+new Vector2(Mathf.Sin(i*1.047f),Mathf.Cos(i*1.047f))*r*.47f,.29f*r,Milk);
                Dot(c,r*.31f,Gold);
            }
        }
        void Marker(Vector2 p,Color color,bool active)
        {
            float f = Mathf.Sin(Time.time*4f);
            float r = unit*(active ? 17+2*f : 10+.8f*f);
            Dot(p+Vector2.up*2*unit,r+3*unit,Shade);
            Dot(p,r+3*unit,Milk);
            Dot(p,r,color);
            if (!active) return;
            Stroke(p+new Vector2(-6,-2)*unit,p+new Vector2(0,4)*unit,3.8f*unit,Ink);
            Stroke(p+new Vector2(0,4)*unit,p+new Vector2(6,-2)*unit,3.8f*unit,Ink);
        }

        // A picture rather than a reading requirement. The flag matches the physical raft.
        void Wish(Vector2 otter)
        {
            Vector2 c = otter + new Vector2(2.55f,-.45f+.07f*Mathf.Sin(Time.time*2))*PixelScale;
            float r = Mathf.Min(.84f*PixelScale,37f*unit);
            Dot(c+new Vector2(-1.45f,.54f)*r,.112f*r,Milk);
            Dot(c+new Vector2(-1.16f,.35f)*r,.18f*r,Milk);
            Card(Box(c,2.18f*r,1.89f*r),Milk);
            Color bark = new Color(.55f,.27f,.15f), wood = new Color(.91f,.54f,.21f);
            Stroke(c+new Vector2(-.42f,-.65f)*r,c+new Vector2(-.42f,.18f)*r,.076f*r,bark);
            Shape(Box(c+new Vector2(-.11f,-.46f)*r,.57f*r,.32f*r),Coral,.04f*r);
            Dot(c+new Vector2(-.1f,-.46f)*r,.069f*r,Milk);
            for(int i=0;i<3;i++)
            {
                Vector2 row=c+new Vector2(0,.05f+.18f*i)*r;
                Shape(Box(row,1.39f*r,.21f*r),bark);
                Shape(Box(row+Vector2.down*.028f*r,1.37f*r,.152f*r),wood);
            }
            for(int i=-1;i<=1;i+=2) Shape(Box(c+new Vector2(.46f*i,.22f)*r,.1f*r,.59f*r),Gold);
            Stroke(c+new Vector2(-.69f,.61f)*r,c+new Vector2(.62f,.61f)*r,.08f*r,Leaf);
        }

        void Trail(Vector2 a,Vector2 b)
        {
            if (idle < 2.8f || dragging || busy || panel != Panel.None) return;
            float p = Mathf.Repeat((idle-2.8f)*.61f,1);
            Vector2 Arc(float t) => Vector2.Lerp(a,b,t) + Vector2.down*(33*unit*Mathf.Sin(t*Mathf.PI));
            for (int i=1;i<10;i++) Dot(Arc(i/10f),unit*3,Milk);
            Vector2 at = Arc(p);
            Dot(at,unit*15,new Color(1,1,1,.5f));
            Dot(at,unit*10,Ink);
            Dot(at,unit*7,Gold);
        }

        string Guidance()
        {
            if (busy) return "Mino iş başında!";
            if (RoofMode) return "Mino için bir çatı seç";
            switch (game.step)
            {
                case Step.Merge:
                    if (game.Count(IslandState.Plank)==2) return "İki tahtayı birleştir ve sal yap";
                    if (selected >= 0 && game.pieces[selected]==IslandState.Plank)
                        return "Önce kalan iki dalı birleştir";
                    return selected < 0 ? "Mino için sal yap! İki dalı birleştir" : "Şimdi başka bir dala dokun";
                case Step.Launch: return "Sal hazır! Mino'ya dokun";
                case Step.Site: return "Yuvayı nereye kuralım?";
                case Step.Home: return "Mino yuvasında!";
                case Step.Fetch: return "Yüzen dala dokun, Mino getirsin";
                case Step.Repair: return "Köprüyü onarmak için boşluğa dokun";
                default: return inGarden ? "Çiçek bahçesini buldun!" : "Köprü hazır!";
            }
        }

        Hit LayoutHud(bool draw,Vector2 test,int omit)
        {
            Rect safe = Screen.safeArea;
            if (safe.width < 1 || safe.height < 1) safe = new Rect(0,0,Screen.width,Screen.height);
            safe.y = Screen.height-safe.yMax;
            float u = unit = Mathf.Min(safe.width/890f,safe.height/570f);
            float cx = safe.center.x, y = safe.y+44*u, bottom = safe.yMax-48*u, px = PixelScale;
            Hit result = Hit.None;
            void Touch(Hit id,Vector2 c,float w,float h)
            {
                if (!draw && Box(c,w,h).Contains(test)) result = id;
            }
            void Button(Hit id,float x,float centerY,float width,string text,Color bg,Color fg,float size=21)
            {
                Rect r = Box(new Vector2(x,centerY),width*u,55*u);
                if (draw)
                {
                    if (downHit == id && r.Contains(cursor)) r.y += 3*u;
                    Card(r,bg); Text(r,text,size,fg);
                }
                else if (r.Contains(test)) result = id;
            }
            if (panel != Panel.None)
            {
                float cy = safe.center.y;
                if (draw)
                {
                    Shape(new Rect(0,0,Screen.width,Screen.height),new Color(.035f,.17f,.21f,.63f),0);
                    Card(Box(safe.center,556*u,338*u),Milk,40);
                    string title = panel == Panel.Album ? "Ada albümüm" : panel == Panel.Reset ? "Başa dönelim mi?" : "Ayarlar";
                    Text(Box(new Vector2(cx,cy-116*u),510*u,59*u),title,34,Ink);
                }
                if (panel == Panel.Album)
                {
                    if (draw)
                    {
                        for (int i=0; i<2; i++)
                        {
                            Vector2 c = new Vector2(cx+(i==0 ? -110 : 110)*u,cy-19*u);
                            Stamp(c,55*u,i,game.Stamps>i);
                            Text(Box(c+Vector2.up*73*u,215*u,36*u),i==0 ? "Mino'nun yuvası" : "Çiçek bahçesi",19,Ink);
                        }
                    }
                    Button(Hit.Close,cx,cy+115*u,225,"Adama dön",Deep,Milk);
                }
                else if (panel == Panel.Settings)
                {
                    Button(Hit.Audio,cx,cy-42*u,315,game.muted ? "Sesi aç" : "Sesi kapat",Gold,Ink);
                    Button(Hit.Reset,cx,cy+27*u,315,"Yeniden başla",new Color(.91f,.86f,.77f),Ink);
                    Button(Hit.Close,cx,cy+112*u,230,"Adama dön",Deep,Milk);
                }
                else
                {
                    if (draw)
                    {
                        Text(Box(new Vector2(cx,cy-35*u),510*u,48*u),"Yuva, köprü ve albüm sıfırlanacak.",23,Ink);
                        Text(Box(new Vector2(cx,cy+16*u),510*u,48*u),"Bu işlemi geri alamazsın.",19,Ink);
                    }
                    Button(Hit.Close,cx-115*u,cy+101*u,200,"Vazgeç",Deep,Milk);
                    Button(Hit.Confirm,cx+115*u,cy+101*u,200,"Sıfırla",Coral,Color.white);
                }
                return result;
            }

            if (!busy)
            {
                Vector2 otter = Pixel(mino.position+Vector3.up);
                Touch(Hit.Otter,otter,Mathf.Max(85*u,px*2.8f),Mathf.Max(90*u,px*3.6f));
                if (game.step==Step.Merge || game.step==Step.Launch)
                {
                    if (draw && game.step==Step.Merge) Wish(otter);
                    int first=-1;
                    float nearest=float.MaxValue;
                    for (int i=0; i<4; i++)
                    {
                        if (pieces[i]==null) continue;
                        Vector2 c = Pixel(slots[i]+Vector3.up*.3f);
                        float dst = (test-c).magnitude;
                        if (!draw && i!=omit && dst<nearest &&
                            Box(c,Mathf.Max(px*3.02f,92*u),Mathf.Max(px*2.25f,82*u)).Contains(test))
                        {
                            result = (Hit)((int)Hit.Piece0+i);
                            nearest = dst;
                        }
                        if (first<0) first=i;
                        if (!draw || (i==held && dragging)) continue;
                        bool active = selected==i || game.CanMerge(held>=0 ? held : selected,i);
                        Marker(c+Vector2.down*1.07f*px,active ? Gold : Leaf,active);
                    }
                    if (draw && first>=0)
                    {
                        if (game.step==Step.Launch)
                        {
                            Marker(otter+Vector2.down*px*1.4f,Gold,true);
                            Trail(Pixel(slots[first]),otter);
                        }
                        else
                        {
                            int a = selected>=0 ? selected : first;
                            int b = -1;
                            for (int j=0;j<4;j++) if (game.CanMerge(a,j)) { b=j; break; }
                            if (b<0)
                            {
                                a = System.Array.IndexOf(game.pieces,IslandState.Branch);
                                b = System.Array.LastIndexOf(game.pieces,IslandState.Branch);
                            }
                            if (a>=0 && b>=0) Trail(Pixel(slots[a]),Pixel(slots[b]));
                        }
                    }
                }
                if (RoofMode)
                {
                    for (int i=0;i<2;i++)
                    {
                        Hit id = i==0 ? Hit.Red : Hit.Green;
                        Vector2 c=Pixel(previews[i].position+Vector3.up*1.22f);
                        Touch(id,c,px*4.4f,px*4.35f);
                        Button(id,c.x,Pixel(previews[i].position).y+1.06f*px,158,i==0 ? "Mercan" : "Yaprak",
                               i==0 ? Coral : Leaf,Color.white);
                    }
                }
                else if (game.step == Step.Site)
                {
                    for (int i=0;i<3;i++)
                    {
                        Vector2 c=Pixel(sites[i]);
                        Touch((Hit)((int)Hit.Site0+i),c,px*3.9f,px*3.8f);
                        if (!draw) continue;
                        for (int j=0;j<18;j++)
                        {
                            float a=j*Mathf.PI/9+Time.time*.35f;
                            Dot(c+new Vector2(1.62f*Mathf.Cos(a),.95f*Mathf.Sin(a))*px,4.4f*u,Milk);
                        }
                        Dot(c,29*u,Milk);
                        Dot(c,25*u,Gold);
                        Text(Box(c,50*u,50*u),(i+1).ToString(),27,Ink);
                    }
                }
                else if (game.step==Step.Fetch || game.step==Step.Repair)
                {
                    Vector2 p=Pixel(game.step==Step.Fetch ? Drift : Dock), gap=Pixel(Gap);
                    Touch(Hit.Stick,p,3.4f*px,2.6f*px);
                    if (draw && !dragging) Marker(p+Vector2.down*px,selected==4 ? Leaf : Gold,true);
                    if (game.step==Step.Repair)
                    {
                        Touch(Hit.Bridge,gap,3.75f*px,3.3f*px);
                        if (draw)
                        {
                            Marker(gap,Gold,true);
                            Trail(p,gap);
                        }
                    }
                }
                if (!RoofMode && game.HasHome)
                {
                    if (game.step==Step.Home) Touch(Hit.Next,Pixel(Gap),3.5f*px,3.3f*px);
                    if (game.step==Step.Garden) Touch(Hit.Visit,Pixel(Gap),3.5f*px,3.3f*px);
                }
            }

            float right = safe.xMax-16*u;
            if (draw)
            {
                Rect brand=new Rect(safe.x+16*u,safe.y+16*u,225*u,57*u);
                Card(brand,Deep);
                Vector2 badge=brand.center+Vector2.left*82*u;
                Stamp(badge,21*u,0,true);
                Text(new Rect(brand.x+55*u,brand.y,163*u,brand.height),"Samur Koyu",23,Milk);
            }
            Button(Hit.Album,right-241*u,y,184,"Albüm   "+game.Stamps+" / 2",Milk,Ink,20);
            Button(Hit.Settings,right-67*u,y,135,"Ayarlar",Milk,Ink,20);
            bool change = game.HasHome && !busy;
            bool action = change && !RoofMode && (game.step==Step.Garden || game.step==Step.Home);
            if (change)
                Button(Hit.Change,safe.x+102*u,bottom,170,changingRoof ? "Vazgeç" : "Çatı değiştir",Milk,Ink);
            if (action)
                Button(game.step==Step.Home ? Hit.Next : Hit.Visit,right-103*u,bottom,206,
                    game.step==Step.Home ? "Köprüyü onar" : inGarden ? "Yuvaya dön" : "Bahçeye git",Gold,Ink);
            if (draw)
            {
                float leftBound = change ? safe.x+201*u : safe.x+16*u;
                float rightBound = action ? right-220*u : right;
                Rect r=Box(new Vector2((leftBound+rightBound)*.5f,bottom),Mathf.Min(538*u,rightBound-leftBound),60*u);
                Card(r,Deep);
                Text(r,Guidance(),23,Milk);
                if (IslandSave.IsVolatile)
                    Text(Box(new Vector2(cx,bottom-57*u),485*u,37*u),"Kayıt yapılamadı. İlerleme geçici.",18,Ink);
                float age=(Time.time-lastBurst)/.83f;
                if (age>=0 && age<1)
                {
                    Vector2 center=Pixel(burstCenter);
                    for (int i=0;i<22;i++)
                    {
                        float a=i*2.39996f, distance=(75+9*(i%7))*u*age;
                        Vector2 p=center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*distance +
                                  Vector2.up*(age*(age-.67f)*123*u);
                        Dot(p,(1-age)*u*(6+i%4),sparks[i%4]);
                    }
                }
            }
            return result;
        }
    }
}

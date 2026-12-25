using UnityEngine;

public partial class R33Garage
{
    static readonly Color Cream = new(1,.9f,.78f);
    static readonly Color Red = new(1,.19f,.25f);
    static readonly Color Gold = new(1,.72f,.15f);
    static readonly Color Muted = new(.67f,.64f,.67f);
    static readonly Color Dark = new(.09f,.08f,.11f,.96f);
    static readonly Color Edge = new(.29f,.25f,.29f);
    static readonly Color[] Palette = { new(.055f,.06f,.08f), new(.6f,.61f,.65f), new(.73f,.45f,.21f),
        new(.26f,.27f,.31f), new(.96f,.95f,.91f), new(.92f,.05f,.13f), new(1,.59f,.07f),new(.6f,.86f,.15f) };
    static readonly string[] Tabs = {"EXTERIOR","WHEELS","AERO","STANCE","PERFORMANCE"};
    static readonly string[] Views = {"HERO  3/4","FRONT","REAR","SIDE","TOP","WHEEL"};
    static readonly string[] Finishes = {"OEM","METAL","GLOSS","MATTE","SATIN"};
    int tab, picker = -1;
    float hue, saturation, value;
    string hex;
    bool editing;
    Texture2D wheelTexture;
    GUIStyle type;
    float top;
    int dragId;

    void Text(Rect r,string label,int size,Color tint,TextAnchor anchor=TextAnchor.MiddleLeft,bool italic=false)
    {
        type ??= new GUIStyle(GUI.skin.label) { padding = new RectOffset(), clipping=TextClipping.Clip };
        type.fontStyle = italic ? FontStyle.BoldAndItalic : FontStyle.Bold;
        type.fontSize = size;
        type.alignment = anchor;
        type.normal.textColor = tint;
        GUI.Label(r,label,type);
    }

    static void Fill(Rect r,Color color,float radius=0)
    {
        GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,radius);
    }

    bool Button(Rect r,string title,bool active=false,bool primary=false)
    {
        bool hover = r.Contains(Event.current.mousePosition) && GUI.enabled;
        var accent = active || hover;
        Fill(r,accent ? Red : Edge,6);
        Fill(new Rect(r.x+1,r.y+1,r.width-2,r.height-2),primary ? new Color(.82f,.075f,.15f) :
            accent ? new Color(.29f,.065f,.108f) : new Color(.135f,.122f,.156f),5);
        Text(r,title,13,GUI.enabled ? primary ? Color.white : accent ? Cream : new Color(.83f,.8f,.81f) : Edge,TextAnchor.MiddleCenter);
        return GUI.Button(r,GUIContent.none,GUIStyle.none);
    }

    void SelectTab(int index)
    {
        tab = index;
        picker = -1;
        studio.Select(index switch { 1=>5,2=>2,3=>3,_=>0 });
    }

    void Undo()
    {
        if (undo.Count==0) return;
        draft = undo.Pop();
        Apply(draft);
        picker = -1;
    }

    void Change(Tune next)
    {
        if (next.Equals(draft)) return;
        if (!editing) undo.Push(draft);
        editing = true;
        draft = next;
        Apply(draft);
    }

    void StartPicker(int target,Color current)
    {
        picker = target;
        GUI.FocusControl(null);
        Color.RGBToHSV(current,out hue,out saturation,out value);
        hex = ColorUtility.ToHtmlStringRGB(current);
        if (wheelTexture) return;
        wheelTexture = new Texture2D(160,160,TextureFormat.RGBA32,false);
        for (int y=0;y<160;y++)
        for (int x=0;x<160;x++)
        {
            Vector2 p = new Vector2(x-79.5f,y-79.5f)/79;
            wheelTexture.SetPixel(x,y,p.magnitude>1 ? Color.clear :
                Color.HSVToRGB(Mathf.Repeat(Mathf.Atan2(p.y,p.x)/(2*Mathf.PI),1),p.magnitude,1));
        }
        wheelTexture.Apply();
    }

    Color Swatches(float x,float y,int id,string title,Color current,Color[] choices)
    {
        Text(new Rect(x,y,184,23),title,13,Muted);
        Text(new Rect(x+174,y,102,23),"#"+ColorUtility.ToHtmlStringRGB(current),13,Cream,TextAnchor.MiddleRight);
        for(int i=0;i<choices.Length;i++)
        {
            var r = new Rect(x+i*35,y+32,30,30);
            bool selected = ColorUtility.ToHtmlStringRGB(current)==ColorUtility.ToHtmlStringRGB(choices[i]);
            if(selected) Fill(new Rect(r.x-2,r.y-2,34,34),Red,17);
            Fill(r,selected?Cream:Edge,15);
            Fill(new Rect(r.x+2,r.y+2,26,26),choices[i],13);
            if(GUI.Button(r,GUIContent.none,GUIStyle.none)) current = choices[i];
        }
        if(Button(new Rect(x,y+71,276,29),"CUSTOM COLOUR    +")) StartPicker(id,current);
        return current;
    }

    bool Drag(Rect area,int id)
    {
        var e = Event.current;
        if(e.type==EventType.MouseDown && e.button==0 && area.Contains(e.mousePosition))
        {
            dragId=id;
            GUIUtility.hotControl=id;
        }
        if (dragId!=id || (e.type!=EventType.MouseDrag && e.type!=EventType.MouseDown)) return false;
        e.Use();
        return true;
    }

    float Slider(float x,float y,string label,float number,float min,float max,string units,int decimals=2)
    {
        float t=Mathf.InverseLerp(min,max,number);
        var r = new Rect(x,y+21,348,21);
        if(Drag(r,GUIUtility.GetControlID(FocusType.Passive,r)))
        {
            t=Mathf.Clamp01((Event.current.mousePosition.x-x)/r.width);
            number=Mathf.Lerp(min,max,t);
        }
        Text(new Rect(x,y,226,22),label,13,Muted);
        Text(new Rect(x+211,y,137,22),number.ToString("F"+decimals)+units,15,Cream,TextAnchor.MiddleRight);
        Fill(new Rect(x,y+30,348,4),Edge);
        Fill(new Rect(x,y+30,t*348,4),Red);
        Fill(new Rect(x+t*348-6,y+26,12,12),Cream,6);
        return number;
    }

    void Picker(float y)
    {
        var disc = new Rect(60,y,110,110);
        GUI.DrawTexture(disc,wheelTexture);
        if (Drag(disc,GUIUtility.GetControlID(FocusType.Passive,disc)))
        {
            var p = Event.current.mousePosition-disc.center;
            if (value == 0) value = 1;
            saturation = Mathf.Clamp01(p.magnitude/55);
            hue = Mathf.Repeat(Mathf.Atan2(-p.y,p.x)/(Mathf.PI*2),1);
            hex = ColorUtility.ToHtmlStringRGB(Color.HSVToRGB(hue,saturation,value));
        }
        var pt = disc.center+new Vector2(Mathf.Cos(hue*2*Mathf.PI),-Mathf.Sin(hue*2*Mathf.PI))*saturation*55;
        Fill(new Rect(pt.x-6,pt.y-6,12,12),Color.black,6);
        Fill(new Rect(pt.x-4,pt.y-4,8,8),Color.white,4);
        float v = Slider(210,y+20,"BRIGHTNESS",value,0,1,"");
        if (v!=value) { value=v; hex=ColorUtility.ToHtmlStringRGB(Color.HSVToRGB(hue,saturation,value)); }
        Text(new Rect(605,y+16,140,20),"HEX   /   RGB",13,Muted);
        var input = GUI.TextField(new Rect(605,y+45,130,35),hex,7,new GUIStyle(GUI.skin.textField){fontSize=18,alignment=TextAnchor.MiddleCenter});
        if (input!=hex)
        {
            hex=input.TrimStart('#').ToUpperInvariant();
            if(hex.Length==6 && ColorUtility.TryParseHtmlString("#"+hex,out var parsed))
                Color.RGBToHSV(parsed,out hue,out saturation,out value);
        }
        var tint = Color.HSVToRGB(hue,saturation,value);
        Fill(new Rect(760,y+20,96,64),tint,6);
        var next=draft;
        if (picker==0) next.body=tint;
        if (picker==1) next.rim=tint;
        if (picker==2) next.brakes=tint;
        if(hex.Length==6 && ColorUtility.TryParseHtmlString("#"+hex,out _))
        {
            if (Event.current.type != EventType.Repaint && Event.current.type != EventType.Layout) Change(next);
        }
        else Text(new Rect(605,y+80,280,22),"Enter six hex digits",13,Gold);
        GUI.enabled = hex.Length == 6 && ColorUtility.TryParseHtmlString("#"+hex,out _);
        if(Button(new Rect(919,y+31,215,40),"DONE",true)) picker=-1;
        GUI.enabled = true;
    }

    void Controls(float y)
    {
        if(picker>=0) { Picker(y); return; }
        var t=draft;
        switch(tab)
        {
            case 0:
                t.body=Swatches(42,y,0,"BODY PAINT",t.body,finishes);
                Text(new Rect(374,y,210,23),"PAINT FINISH",13,Muted);
                for(int i=0;i<5;i++)
                    if(Button(new Rect(374+i*79,y+31,73,34),Finishes[i],t.finish==i)) t.finish=i;
                Text(new Rect(374,y+71,390,29),"Drag to orbit     /     Scroll to zoom",14,Muted);
                t.rim=Swatches(811,y,1,"RIM COLOUR",t.rim,Palette);
                if(Button(new Rect(1112,y+31,126,69),"CALIPERS",false)) { SelectTab(1); StartPicker(2,t.brakes); }
                break;
            case 1:
                t.rim=Swatches(42,y,1,"RIM COLOUR",t.rim,Palette);
                t.brakes=Swatches(435,y,2,"CALIPERS",t.brakes,Palette);
                t.width=Slider(856,y+20,"WHEEL WIDTH",t.width,.88f,1.12f," x");
                break;
            case 2:
                if(Button(new Rect(42,y+12,252,38),t.wing?"REAR WING   /   ON":"REAR WING   /   OFF",t.wing)) t.wing=!t.wing;
                if(t.wing) t.angle=Slider(386,y+12,"BLADE ANGLE",t.angle,-10,20,"°",1);
                if(Button(new Rect(857,y+12,335,38),studio.inspect?"CLOSE PANELS":"INSPECT   /   OPEN PANELS",studio.inspect))
                {
                    studio.inspect=!studio.inspect;
                    studio.Select(studio.inspect?0:2);
                }
                Text(new Rect(42,y+68,850,24),"Doors, hood, roof and engine cover    /    Preview only",13,Muted);
                break;
            case 3:
                t.ride=Slider(42,y+15,"RIDE HEIGHT",t.ride,-.035f,.055f," m",3);
                t.camber=Slider(456,y+15,"CAMBER",t.camber,0,5,"°",1);
                t.spring=Slider(870,y+15,"SPRING RATE",t.spring,28500,53000," N/m",0);
                break;
            case 4:
                t.power=Slider(42,y+15,"TORQUE",t.power,.8f,1.65f," x");
                t.grip=Slider(456,y+15,"TYRE GRIP",t.grip,.82f,1.55f," x");
                t.awd=Slider(870,y+15,"FRONT TORQUE",t.awd,.1f,.6f,"");
                Meter(42,y+67,Mathf.InverseLerp(.8f,1.65f,t.power));
                Meter(456,y+67,Mathf.InverseLerp(.82f,1.55f,t.grip));
                Meter(870,y+67,Mathf.InverseLerp(.1f,.6f,t.awd));
                break;
        }
        Change(t);
    }

    void Meter(float x,float y,float amount)
    {
        for(int i=0;i<34;i++)
        {
            float f=i/33f;
            var color=f<.5f?Color.Lerp(new Color(.16f,1,.42f),Color.yellow,2*f):Color.Lerp(Color.yellow,Red,2*f-1);
            Fill(new Rect(x+i*10,y,7,13),i<amount*34?color:Edge);
        }
    }

    void OnGUI()
    {
        if(!open) return;
        studio.HandleOrbit(Event.current);
        GUI.depth=-20;
        var previous=GUI.matrix;
        float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
        float w=Screen.width/scale;
        float h=Screen.height/scale;
        top=h*.665f;
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        if(Event.current.rawType==EventType.MouseUp || Event.current.rawType==EventType.MouseDown)
        {
            if(dragId!=0) GUIUtility.hotControl=0;
            dragId=0;
            editing=false;
        }
        Fill(new Rect(0,top,w,h-top),new Color(.04f,.035f,.054f));
        GUI.matrix*=Matrix4x4.Translate(new Vector3((w-1280)/2,top,0));
        Fill(new Rect(18,0,1244,h-top+12),Dark,15);
        Fill(new Rect(34,0,1212,1),Edge);
        Fill(new Rect(32,0,115,3),Red);
        Fill(new Rect(1135,0,110,3),Red);
        Text(new Rect(42,6,130,40),"AGERA",28,Cream,TextAnchor.MiddleLeft,true);
        Text(new Rect(153,8,192,38),"GT   /   GARAGE",16,Red,TextAnchor.MiddleLeft,true);
        for(int i=0;i<6;i++)
            if(Button(new Rect(347+i*93,10,87,32),Views[i],studio.view==i)) studio.Select(i);
        if(Button(new Rect(956,10,124,32),studio.lights?"LIGHTS   ON":"LIGHTS   OFF",studio.lights)) studio.ToggleLights();
        if(Button(new Rect(1090,10,148,32),studio.rotating?"II   ROTATING":"ROTATE",studio.rotating))studio.rotating=!studio.rotating;
        Fill(new Rect(42,51,1196,1),Edge);
        for(int i=0;i<Tabs.Length;i++)
        {
            var r=new Rect(42+i*152,54,145,31);
            Text(r,Tabs[i],14,tab==i?Cream:Muted,TextAnchor.MiddleCenter);
            if(i==tab)Fill(new Rect(r.x,84,r.width,2),Red);
            if(GUI.Button(r,GUIContent.none,GUIStyle.none)) SelectTab(i);
        }
        if(!draft.Equals(saved))Text(new Rect(952,53,286,30),"UNSAVED CHANGES",12,Gold,TextAnchor.MiddleRight);
        Controls(90);
        float footer=h-top-37;
        Fill(new Rect(42,footer-6,1196,1),Edge);
        if(Button(new Rect(42,footer,145,32),"RESTORE STOCK")) Change(factory);
        GUI.enabled=undo.Count>0;
        if(Button(new Rect(197,footer,104,32),"UNDO")) Undo();
        GUI.enabled=true;
        bool cancel=Button(new Rect(875,footer,143,32),"CANCEL   [ESC]");
        bool save=Button(new Rect(1028,footer,210,32),"SAVE & DRIVE   [G]",true,true);
        GUI.matrix=previous;
        if(save || cancel) Exit(save);
    }
}


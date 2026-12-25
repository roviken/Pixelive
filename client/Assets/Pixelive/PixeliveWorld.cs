using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;
using UnityEngine.UIElements;
using Colyseus;

public sealed class PixeliveWorld : MonoBehaviour
{
    [Serializable] public class Avatar { public string id, name; public float x, y; }
    [Serializable] public class Snapshot { public Avatar[] players; }
    interface IController { Vector2Int Read(); }
    sealed class KeyboardController : IController
    {
        public Vector2Int Read()
        {
            var k = Keyboard.current;
            if (k == null || !Application.isFocused) return Vector2Int.zero;
            int x = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1 : 0)
                  - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1 : 0);
            int y = (k.wKey.isPressed || k.upArrowKey.isPressed ? 1 : 0)
                  - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1 : 0);
            return new Vector2Int(Math.Sign(x+y), Math.Sign(y-x));
        }
    }
    readonly IController controller = new KeyboardController();
    readonly Dictionary<string,SpriteRenderer> actors = new();
    Room<NoState> room;
    Camera cam;
    Sprite block;
    TextField alias;
    Label status;
    Button button;
    float nextSend, nextLog;
    Vector2Int previous;
    bool busy;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "SampleScene")
            new GameObject("Pixelive").AddComponent<PixeliveWorld>();
    }
    static Vector3 Project(float x,float y) => new((x-y)*.5f,(x+y)*.25f,0);
    static Sprite MakeSprite(bool diamond)
    {
        int w=diamond?64:16, h=32;
        var tex=new Texture2D(w,h,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
        for(int y=0;y<h;y++) for(int x=0;x<w;x++)
        {
            float d=Mathf.Abs(x+.5f-w/2f)+2*Mathf.Abs(y+.5f-h/2f);
            Color c=diamond ? (d>32?Color.clear:d>30?Color.gray:Color.white)
                : (x==0||x==15||y==0||y==31||((x==5||x==10)&&y>=21&&y<=24)?Color.black:Color.white);
            tex.SetPixel(x,y,c);
        }
        tex.Apply();
        return Sprite.Create(tex,new Rect(0,0,w,h),new Vector2(.5f,diamond?.5f:0),64,0,SpriteMeshType.FullRect);
    }
    SpriteRenderer Place(string title, Vector3 pos,Color tint,int bias)
    {
        var r=new GameObject(title).AddComponent<SpriteRenderer>();
        r.sprite=block; r.color=tint; SetPosition(r,pos,bias);
        return r;
    }
    static void SetPosition(SpriteRenderer r, Vector3 pos,int bias)
    {
        r.transform.position=pos;
        r.sortingOrder=-Mathf.RoundToInt(pos.y*1000)*4+bias;
    }
    void Start()
    {
        Application.runInBackground=true;
        Application.targetFrameRate=60;
        cam=Camera.main;
        cam.orthographic=true; cam.orthographicSize=3.2f;
        cam.clearFlags=CameraClearFlags.SolidColor; cam.backgroundColor=new Color32(20,39,54,255);
        var grid=new GameObject("Isometric",typeof(Grid)).GetComponent<Grid>();
        grid.cellLayout=GridLayout.CellLayout.Isometric;
        grid.cellSize=new Vector3(1,.5f,1);
        var map=new GameObject("Ground",typeof(Tilemap),typeof(TilemapRenderer)).GetComponent<Tilemap>();
        map.transform.SetParent(grid.transform,false);
        map.tileAnchor=Vector3.zero;
        map.GetComponent<TilemapRenderer>().sortingOrder=-20000;
        var tile=ScriptableObject.CreateInstance<Tile>();
        tile.sprite=MakeSprite(true); tile.color=new Color32(125,172,169,255);
        for(int x=-7;x<=7;x++) for(int y=-7;y<=7;y++) map.SetTile(new Vector3Int(x,y,0),tile);
        block=MakeSprite(false);
        foreach(var cell in new[]{new Vector2Int(2,-2),new(-3,1),new(0,3),new(4,2)})
            Place("Post",Project(cell.x,cell.y),new Color32(45,92,89,255),0).transform.localScale=new Vector3(2,2,1);
        var panel=ScriptableObject.CreateInstance<PanelSettings>();
        panel.themeStyleSheet=Resources.Load<ThemeStyleSheet>("PixeliveTheme");
        var doc=gameObject.AddComponent<UIDocument>();
        doc.panelSettings=panel;
        var root=doc.rootVisualElement;
        root.style.paddingLeft=14; root.style.paddingTop=14; root.style.alignItems=Align.FlexStart;
        status=new Label("PIXELIVE  /  WASD or arrows");
        status.style.color=Color.white; status.style.backgroundColor=(Color)new Color32(20,39,54,235);
        alias=new TextField(){maxLength=12,value="Guest"+UnityEngine.Random.Range(1000,10000)};
        alias.style.width=180;
        button=new Button(Toggle){text="Join world"}; button.style.width=180;
        root.Add(status); root.Add(alias); root.Add(button);
    }
    async void Toggle()
    {
        if (busy) return;
        busy=true; button.SetEnabled(false);
        try
        {
            if(room!=null) { var old=room; ResetRoom("Left"); await old.Leave(); return; }
            status.text="Connecting...";
            var joined=await new Colyseus.Client("ws://127.0.0.1:2567").JoinOrCreate("world",
                new Dictionary<string,object>{{"name",alias.value}});
            if(!this){await joined.Leave();return;}
            room=joined;
            joined.OnLeave+=code=>{if(this && room==joined) ResetRoom("Disconnected "+code);};
            joined.OnMessage<string>("world",json=>{if(this && room==joined) Render(json);});
            button.text="Leave"; alias.style.display=DisplayStyle.None;
            Debug.Log("Joined "+joined.RoomId+" self="+joined.SessionId);
        }
        catch(Exception e){ Debug.LogException(e); if(this) ResetRoom("Connection failed"); }
        finally { busy=false; if(this) button.SetEnabled(true); }
    }
    void ResetRoom(string message)
    {
        room=null;
        foreach(var r in actors.Values) Destroy(r.gameObject);
        actors.Clear(); status.text=message; button.text="Join world"; alias.style.display=DisplayStyle.Flex;
    }
    void Render(string json)
    {
        var players=JsonUtility.FromJson<Snapshot>(json).players;
        string title=room.RoomId+"  "+players.Length+"/2";
        foreach(var p in players)
        {
            bool self=p.id==room.SessionId;
            title+="  "+(self?"You: ":"")+p.name;
            if(!actors.TryGetValue(p.id,out var r))
                actors[p.id]=r=Place(p.name,Vector3.zero,self?new Color32(255,201,87,255):new Color32(245,116,117,255),self?2:1);
            SetPosition(r,Project(p.x,p.y),self?2:1);
        }
        foreach(var id in new List<string>(actors.Keys))
            if(!Array.Exists(players,p=>p.id==id)){Destroy(actors[id].gameObject);actors.Remove(id);}
        status.text=title;
        if(Debug.isDebugBuild && Time.unscaledTime>=nextLog){Debug.Log(json);nextLog=Time.unscaledTime+.5f;}
    }
    void Update()
    {
        if(room==null)return;
        if(actors.TryGetValue(room.SessionId,out var me))
            cam.transform.position=Vector3.Lerp(cam.transform.position,me.transform.position+Vector3.back*10,1-Mathf.Exp(-10*Time.deltaTime));
        var v=controller.Read();
        if(v==previous && Time.unscaledTime<nextSend)return;
        previous=v; nextSend=Time.unscaledTime+.1f;
        _=room.Send("move",v.x+","+v.y);
    }
    void OnDestroy(){if(room!=null) _=room.Leave();}
}

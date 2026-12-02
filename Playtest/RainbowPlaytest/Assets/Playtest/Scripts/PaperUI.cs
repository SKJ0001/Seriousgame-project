using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Rainbow.Playtest
{
    [DefaultExecutionOrder(-900)]
    public class PaperUI : MonoBehaviour
    {
        public BottleFlow flow;
        public Font font;
        public Texture2D paperTexture, cursor, hoverCursor;
        [SerializeField] float daySeconds = 240;
        public static PaperUI Instance { get; private set; }
        public static bool Active => Instance && Instance.enabled;
        public bool Started { get; private set; }
        public float Elapsed { get; private set; }
        public const string Opening = "우리는 무지개빛 바다 위에 살아간다.\n나는 건짐꾼. 오늘도 물 아래에서 잊힌 것을 건져 올린다.";
        public const string Ending = "하루가 저물었다. 오늘은 여기까지 하고 돌아가자.\n(개발 중입니다.)";
        static readonly Color Cream = new(0.95f,0.92f,0.83f), Ink = new(0.018f,0.035f,0.075f);
        static readonly Color Pink = new(0.85f,0.46f,0.58f), Mint = new(0.57f,0.80f,0.71f);
        Color Accent => LensController.EarthEye ? Mint : Pink;
        bool starting;
        Texture2D currentCursor;
        GUIStyle style;
        readonly Dictionary<(string,int), (string[],float[],float)> lines = new();
        void Awake()
        {
            Instance = this;
            SetGameplay(false);
        }
        void SetGameplay(bool value) => flow.enabled = flow.world.enabled = flow.pointer.enabled = flow.lens.enabled = flow.journal.enabled = value;
        void Update()
        {
            if (!Started)
            {
                if (!starting && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) StartCoroutine(Begin());
                return;
            }
            if (flow.State == BottleFlow.Phase.Ending || flow.State == BottleFlow.Phase.End) return;
            Elapsed += Time.deltaTime;
            if (Elapsed >= daySeconds) flow.FinishDay();
        }
        IEnumerator Begin()
        {
            starting = true; yield return null;
            Started = true; SetGameplay(true);
        }
        Vector2 GuiPointer
        {
            get {var p=WorldPointer.Position;float scale=Screen.height/720f;return new Vector2(p.x/scale,(Screen.height-p.y)/scale);}
        }
        void LateUpdate()
        {
            var icon=flow.pointer.Hovered || flow.journal.IsOpen ? hoverCursor : cursor;
            if (icon != currentCursor) {currentCursor=icon;Cursor.SetCursor(icon,Vector2.zero,CursorMode.Auto);}
        }
        void Paper(Rect rect, float angle=0, Color? tint=null)
        {
            var old=GUI.matrix;GUIUtility.RotateAroundPivot(angle,rect.center);
            GUI.color=tint??Color.white;GUI.DrawTexture(rect,paperTexture);GUI.color=Color.white;GUI.matrix=old;
        }
        void Rule(Rect rect,Color color) {GUI.color=color;GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=Color.white;}
        void Print(Rect rect,string text,int size=24,bool centered=true,Color? color=null)
        {
            style??=new GUIStyle {font=font,alignment=TextAnchor.UpperLeft,clipping=TextClipping.Overflow};style.fontSize=size;
            if(!lines.TryGetValue((text,size),out var line))
            {
                var chars=new string[text.Length];var widths=new float[text.Length];float total=0;
                for(int i=0;i<text.Length;i++){chars[i]=text[i].ToString();widths[i]=style.CalcSize(new GUIContent(chars[i])).x;total+=widths[i];}
                line=(chars,widths,total);lines[(text,size)]=line;
            }
            float x=rect.x+(centered?(rect.width-line.Item3)*0.5f:0),y=rect.y+(rect.height-size)*0.5f-2;
            Color ink=color??Ink;
            for(int i=0;i<line.Item1.Length;i++)
            {
                float offset=((i*13+text.Length)%5-2)*0.16f;
                var r=new Rect(x,y+offset,line.Item2[i]+4,size*1.5f);var matrix=GUI.matrix;
                GUIUtility.RotateAroundPivot(((i*7)%3-1)*0.24f,r.center);
                style.normal.textColor=new Color(ink.r,ink.g,ink.b,ink.a*0.13f);GUI.Label(new Rect(r.x+0.6f,r.y+0.4f,r.width,r.height),line.Item1[i],style);
                style.normal.textColor=ink;GUI.Label(r,line.Item1[i],style);GUI.matrix=matrix;x+=line.Item2[i];
            }
        }
        void Button(Rect rect,string label,int size=28)
        {
            bool hover=rect.Contains(GuiPointer);
            Paper(rect,0,hover?Color.Lerp(Color.white,Accent,0.55f):Color.white);
            Rule(new Rect(rect.x+14,rect.yMax-7,rect.width-28,2),hover?Ink:Accent);
            Print(rect,label,size);
        }
        void OnGUI()
        {
            if (!paperTexture || !font) return;
            GUI.depth=-200;float scale=Screen.height/720f,width=Screen.width/scale;
            GUI.matrix=Matrix4x4.Scale(Vector3.one*scale);GUI.color=Color.white;
            if (!Started)
            {
                Rule(new Rect(0,0,width,720),Cream);Paper(new Rect(width/2-555,90,1110,540),-0.4f);
                Rule(new Rect(width/2-80,168,160,5),Pink);
                Print(new Rect(0,202,width,60),"무지개 수면 아래",40);
                Print(new Rect(0,314,width,44),Opening.Split('\n')[0],28);
                Print(new Rect(0,362,width,44),Opening.Split('\n')[1],28);
                Button(new Rect(width/2-140,482,280,58),"클릭하여 시작",24);
            }
            else if(flow.State==BottleFlow.Phase.Ending||flow.State==BottleFlow.Phase.End)
            {
                Rule(new Rect(0,0,width,720),Cream);
                Paper(new Rect(width/2-535,180,1070,360),0.4f);
                Rule(new Rect(width/2-50,253,100,4),Accent);
                Print(new Rect(0,307,width,54),Ending.Split('\n')[0],30);
                Print(new Rect(0,380,width,46),Ending.Split('\n')[1],22);
            }
            else if(flow.journal.IsOpen) Journal();
            else
            {
                if(flow.State==BottleFlow.Phase.Inspecting)
                {
                    Paper(new Rect(width/2-356,18,712,60),-0.2f);
                    Print(new Rect(width/2-340,26,680,42),"드래그 : 돌리기   휠 : 확대   우클릭 / ESC : 보관",22);
                }
                else
                {
                    Paper(new Rect(18,624,355,80),-0.7f);
                    Print(new Rect(34,635,325,26),"A / D  둘러보기   W / S  가까이",18,false);
                    Print(new Rect(34,668,325,24),"마우스로 가리키고 클릭",18,false);
                    if(flow.CanUseHand) Hand(width);
                    if(flow.State==BottleFlow.Phase.Rising||flow.State==BottleFlow.Phase.Floating)
                    {
                        var target=System.Array.Find(flow.items,item=>item.stage==flow.Stage);
                        var p=flow.world.camReal.WorldToViewportPoint(target.transform.position);
                        if(p.z<0||p.x<0||p.x>1)
                        {
                            Paper(new Rect(width/2-240,92,480,44),0.2f);
                            Print(new Rect(width/2-234,94,468,38),"뒤쪽에 무언가 떠오르고 있다. A / D",20);
                        }
                    }
                    string status=flow.State==BottleFlow.Phase.Hooking?"끌어오는 중...":flow.pointer.Hovered?(flow.journal.Hovered?"클릭 : 가방 열기":"클릭 : 건져 올리기"):"";
                    if(status.Length>0){Paper(new Rect(width/2-140,550,280,44),0.3f);Print(new Rect(width/2-135,550,270,40),status,20);}
                }
                Paper(new Rect(width-198,20,178,42),0.5f);
                Print(new Rect(width-192,24,166,32),LensController.EarthEye?"아랫눈  /  SPACE":"기본눈  /  SPACE",16);
                Rule(new Rect(width-188,56,152,3),Accent);
                if(flow.lens.HintVisible&&flow.lens.UnderwaterHint&&!flow.lens.InputBlocked)
                {
                    Paper(new Rect(width/2-382,458,764,104),-0.4f);
                    var text=LensController.UnderwaterHintText.Split('\n');
                    Print(new Rect(width/2-368,477,736,32),text[0],24);
                    Print(new Rect(width/2-368,519,736,28),text[1],20);
                }
            }
            if(!Application.isEditor&&Application.isFocused)
            {
                var p=GuiPointer;GUI.DrawTexture(new Rect(p.x,p.y,36,36),currentCursor?currentCursor:cursor);
            }
            GUI.color=Color.white;GUI.matrix=Matrix4x4.identity;
        }
        void Hand(float width)
        {
            Paper(new Rect(width/2-161,600,322,110),0.4f);
            Print(new Rect(width/2-140,605,280,26),"쥔 물건  /  클릭하여 살펴보기",16);
            for(int i=0;i<BottleFlow.HandSlots;i++)
            {
                var r=BottleFlow.HandRect(i,width);Rule(r,Accent);Paper(new Rect(r.x+2,r.y+2,r.width-4,r.height-4));
                Rule(new Rect(r.x+7,r.yMax-6,r.width-14,2),Accent);
                var item=flow.HandItem(i);
                if(item&&item.slotIcon)GUI.DrawTexture(new Rect(r.x+9,r.y+5,r.width-18,r.height-15),item.slotIcon,ScaleMode.ScaleToFit);
            }
        }
        void Journal()
        {
            var journal=flow.journal;Rect panel=journal.Panel;
            Paper(new Rect(panel.x-10,panel.y-10,panel.width+20,panel.height+20),-0.5f);
            Print(new Rect(panel.x+25,panel.y+18,440,42),journal.PendingItem?"이것을 뭐라고 부를까?":"가방 속 도감",30,false);
            Rule(new Rect(panel.x+30,panel.y+70,panel.width-60,2),Accent);
            if(journal.PendingItem)
            {
                if(journal.PendingItem.slotIcon)GUI.DrawTexture(new Rect(panel.center.x-48,panel.y+90,96,96),journal.PendingItem.slotIcon,ScaleMode.ScaleToFit);
                for(int i=0;i<3;i++)Button(journal.OptionRect(i),journal.PendingItem.namingCandidates[i]);
                Print(new Rect(panel.x+30,panel.y+300,panel.width-60,32),"이름 하나를 골라 주세요.",18);
            }
            else
            {
                Button(journal.CloseRect,"닫기",20);int row=0;
                foreach(var item in flow.items)
                {
                    if(!item.InHand)continue;float y=panel.y+85+row++*69;
                    if(item.slotIcon)GUI.DrawTexture(new Rect(panel.x+66,y,52,52),item.slotIcon,ScaleMode.ScaleToFit);
                    Print(new Rect(panel.x+155,y,390,52),item.ChosenName,28,false);
                    Rule(new Rect(panel.x+155,y+55,390,1),new Color(Ink.r,Ink.g,Ink.b,0.2f));
                }
                if(row==0)Print(new Rect(panel.x+30,panel.y+120,panel.width-60,60),"아직 기록이 없습니다.");
                Print(new Rect(panel.x+30,panel.y+300,panel.width-60,32),"우클릭 / ESC : 닫기",18);
            }
        }
        void OnDestroy()
        {
            if(Instance==this)Instance=null;
            Cursor.SetCursor(null,Vector2.zero,CursorMode.Auto);
        }
    }
}

using UnityEngine;
using UnityEngine.UI;

namespace Reman.ExpandedPostgame
{
    public sealed class IngredientCircle : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();var rect=rectTransform.rect;var center=rect.center;
            mesh.AddVert(center,Color.white,Vector2.zero);
            for(int i=0;i<=48;i++)
            {
                float angle=i*Mathf.PI*2/48;
                mesh.AddVert(center+new Vector2(Mathf.Cos(angle)*rect.width/2,Mathf.Sin(angle)*rect.height/2),Color.white,Vector2.zero);
                if(i>0)mesh.AddTriangle(0,i,i+1);
            }
        }
    }
    public sealed class IngredientArrows : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();float radius=Mathf.Min(rectTransform.rect.width,rectTransform.rect.height)*.44f;
            var center=rectTransform.rect.center;var gold=new Color(.82f,.69f,.39f);
            for(int half=0;half<2;half++)
            {
                float start=half*Mathf.PI+.22f,end=start+Mathf.PI-.62f;
                for(int step=0;step<24;step++)
                {
                    float a=Mathf.Lerp(start,end,step/24f),b=Mathf.Lerp(start,end,(step+1)/24f);int index=mesh.currentVertCount;
                    mesh.AddVert(Point(center,radius,a),gold,Vector2.zero);
                    mesh.AddVert(Point(center,radius,b),gold,Vector2.zero);
                    mesh.AddVert(Point(center,radius-3,b),gold,Vector2.zero);
                    mesh.AddVert(Point(center,radius-3,a),gold,Vector2.zero);
                    mesh.AddTriangle(index,index+1,index+2);mesh.AddTriangle(index,index+2,index+3);
                }
                int head=mesh.currentVertCount;
                mesh.AddVert(Point(center,radius+3,end-.1f),gold,Vector2.zero);
                mesh.AddVert(Point(center,radius-6,end-.1f),gold,Vector2.zero);
                mesh.AddVert(Point(center,radius-1,end+.25f),gold,Vector2.zero);
                mesh.AddTriangle(head,head+1,head+2);
            }
        }
        private static Vector2 Point(Vector2 center,float radius,float angle)=>center+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius;
    }
    internal sealed partial class OutpostWindow
    {
        private static void SetAffordableIcon(Button button,bool available)
        {
            var icon=button.transform.Find("Icon")?.GetComponent<Image>();
            if(icon==null)return;
            icon.material=available?null:GameIntegration.Greyscale;
            icon.color=available?Color.white:new Color(.55f,.55f,.55f,1);
        }
        private static void AddColorBorder(RectTransform card,Color color)
        {
            for(int side=0;side<4;side++)
            {
                var edge=PostgameHud.NewRect("Rarity border",card);
                if(side<2){edge.anchorMin=new Vector2(0,side);edge.anchorMax=new Vector2(1,side);edge.sizeDelta=new Vector2(0,2);}
                else {edge.anchorMin=new Vector2(side-2,0);edge.anchorMax=new Vector2(side-2,1);edge.sizeDelta=new Vector2(2,0);}
                edge.anchoredPosition=Vector2.zero;
                var image=edge.gameObject.AddComponent<Image>();image.color=color;image.raycastTarget=false;
            }
        }
    }
}

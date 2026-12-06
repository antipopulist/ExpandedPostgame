using System;
using System.Collections.Generic;
namespace Reman.ExpandedPostgame
{
    internal sealed class LumberjackGroveLayout
    {
        internal readonly int Side,OffsetX,OffsetY,CoreWidth,CoreHeight;
        internal readonly double Radius;
        internal readonly bool[] Trees,Passage;
        internal LumberjackGroveLayout(double radius,int coreWidth,int coreHeight,double entranceX,double entranceY)
        {
            Radius=radius;Side=(int)Math.Ceiling(radius)*2;CoreWidth=coreWidth;CoreHeight=coreHeight;
            OffsetX=(Side-coreWidth)/2;OffsetY=(Side-coreHeight)/2;
            Trees=new bool[Side*Side];Passage=new bool[Side*Side];
            int x=Math.Max(0,Math.Min(Side-1,(int)Math.Floor(entranceX+OffsetX)));
            int y=Math.Max(0,Math.Min(Side-1,(int)Math.Floor(entranceY+OffsetY)));
            double dx=entranceX-coreWidth/2.0,dy=entranceY-coreHeight/2.0;
            int stepX=Math.Abs(dx)>Math.Abs(dy)?(dx<0?-1:1):0;
            int stepY=stepX==0?(dy<0?-1:1):0;
            for(int px=x,py=y;px>=0&&py>=0&&px<Side&&py<Side;px+=stepX,py+=stepY)Passage[py*Side+px]=true;
            for(y=0;y<Side;y++)for(x=0;x<Side;x++)
            {
                dx=x+.5-Side/2.0;dy=y+.5-Side/2.0;
                Trees[y*Side+x]=dx*dx+dy*dy<radius*radius&&!InCore(x,y)&&!Passage[y*Side+x];
            }
        }
        internal bool InCore(int x,int y)=>x>=OffsetX&&x<OffsetX+CoreWidth&&y>=OffsetY&&y<OffsetY+CoreHeight;
    }
}

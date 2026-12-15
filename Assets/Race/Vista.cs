using UnityEngine;

namespace Starfall
{
    public sealed partial class StarfallGame
    {
        Texture2D painting;

        // The painting bleeds past the safe area. Keep the hood and crescent
        // together even if the screen crops the sides or the hem.
        void Observatory()
        {
            if (!painting) painting=Resources.Load<Texture2D>("Sunfall/Meridian");
            float width=Screen.width/scale, height=Screen.height/scale;
            float ratio=(float)painting.width/painting.height;
            float artWidth=Mathf.Max(width,height*ratio);
            float left=-origin.x/scale, top=-origin.y/scale;
            var canvas=new Rect(left+(width-artWidth)*.65f,top,artWidth,artWidth/ratio);
            GUI.DrawTexture(canvas,painting);
            GUI.DrawTexture(new Rect(left,top,width*.61f,height),shade);

            // Sparse glints in the sunlit air, independent of the menu focus.
            float time=Time.unscaledTime;
            for (int i=0;i<33;i++)
            {
                float t=Mathf.Repeat(time*(.045f+.007f*(i%4))+i*.381966f,1);
                float x=canvas.x+canvas.width*(.39f+Mathf.Repeat(i*.2721f,.56f))+Mathf.Sin(t*5+i)*19;
                float y=canvas.y+canvas.height*(.18f+Mathf.Repeat(i*.631f,.83f)-t*.16f);
                float bright=Mathf.Sin(Mathf.PI*t);
                Box(new Rect(x,y,1.4f+i%2,2.5f), "FFF1BA", .72f*bright*bright, 1);
            }
        }
    }
}

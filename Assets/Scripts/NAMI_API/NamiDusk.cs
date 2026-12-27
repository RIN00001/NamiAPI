using UnityEngine;
using UnityEngine.UI;

/// <summary>Independent moving elements in the same coordinates as the 1672 x 941
/// Veridian landscape. All effects share one UI mesh, including the flock and ripples.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class NamiDusk : MaskableGraphic
{
    public bool still;
    const float W = 1672f, H = 941f;
    float time, next;
    VertexHelper mesh;
    Vector2 scale, origin;
    static readonly Color peach = new Color(1f, .83f, .54f);
    static readonly Color sky = new Color(.78f, .98f, .99f);
    static readonly Color night = new Color(.075f,.13f,.20f);

    void Update()
    {
        if (still || Time.unscaledTime < next) return;
        next = Time.unscaledTime + 1f / 48;
        time = Time.unscaledTime;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (!canvas) return;
        mesh = vh;
        Rect rect = rectTransform.rect;
        scale = new Vector2(rect.width / W, -rect.height / H);
        origin = new Vector2(rect.xMin, rect.yMax);
        // The menu remains legible in the tighter crop used on tablets.
        Rect r = canvas.rootCanvas.GetComponent<RectTransform>().rect;
        float crop = Mathf.Clamp01((1.75f - r.width / r.height) * 2);
        Shade(0, .18f + crop*.34f, 410 + 150*crop, .12f + .40f*crop);
        Shade(410 + 150*crop, .12f + .40f*crop, 780 + 95*crop, 0);
        if (!still)
        {
            float t = time;
            Water(t);
            Steam(t, 1099, 330, 0);
            Steam(t, 1116, 330, 3);
            Birds(t);
            Embers(t);
            Leaves(t);
            float pulse = Mathf.Pow(.5f+.5f*Mathf.Cos(3.2f*t),5);
            Halo(new Vector2(1225,351), 12+15*pulse, new Color(1,.12f,.05f), .54f*pulse);
            Star(1555, 44, 10f, .53f+.44f*Mathf.Sin(t*2.6f), sky);
            for (int i=0;i<8;i++)
            {
                float a = .11f + .08f*Mathf.Sin(t*1.4f+i*3);
                Halo(new Vector2(963+28*i,449 + i*1.6f),25,peach,a);
            }
        }
        mesh = null;
    }

    static float Frac(float x) => x - Mathf.Floor(x);
    static float Seed(int n) => Frac(Mathf.Sin(n * 27.913f + 15f) * 1955.343f);
    static Color Alpha(Color c, float a) { c.a = Mathf.Clamp01(a); return c; }

    void Vertex(Vector2 p, Color c)
    {
        mesh.AddVert(origin + Vector2.Scale(p,scale), c, Vector2.zero);
    }
    void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color first, Color last)
    {
        int j = mesh.currentVertCount;
        Vertex(a,first); Vertex(b,first); Vertex(c,last); Vertex(d,last);
        mesh.AddTriangle(j,j+1,j+2);
        mesh.AddTriangle(j,j+2,j+3);
    }
    void Shade(float left, float a, float right, float b)
    {
        var navy = new Color(.015f,.065f,.11f);
        Quad(new Vector2(left,0), new Vector2(left,H), new Vector2(right,H), new Vector2(right,0), Alpha(navy,a), Alpha(navy,b));
    }
    void Stroke(Vector2 a, Vector2 b, float wa, float wb, Color c)
    {
        Vector2 normal = new Vector2(b.y-a.y,a.x-b.x).normalized * .5f;
        Quad(a-normal*wa,a+normal*wa,b+normal*wb,b-normal*wb,c,c);
    }
    void Halo(Vector2 p, float radius, Color c, float amount)
    {
        if (amount <= .008f) return;
        int j=mesh.currentVertCount;
        Vertex(p,Alpha(c,amount));
        for (int i=0;i<12;i++)
        {
            float k=i * Mathf.PI / 6;
            Vertex(p+new Vector2(Mathf.Sin(k),Mathf.Cos(k))*radius,Alpha(c,0));
            mesh.AddTriangle(j,j+1+i,j+1+(i+1)%12);
        }
    }
    void Star(float x,float y,float extent,float a,Color c)
    {
        var p=new Vector2(x,y);
        Halo(p,extent*1.65f,c,a*.35f);
        for(int i=0;i<4;i++)
        {
            Vector2 end=i<2 ? Vector2.up*extent : Vector2.right*extent*.65f;
            Stroke(p,p+(i%2==0 ? end : -end),extent*.32f,0,Alpha(c,a));
        }
    }

    // Horizontal glints stay inside the open stretches of river. Their phases follow
    // two travelling waves, with a faster, finer band below the outflow pipes.
    void Water(float t)
    {
        for (int i=0;i<154;i++)
        {
            float h=Seed(i+61), k=Seed(i+412);
            float y=537+h*314;
            float l=Mathf.Lerp(614,1120,h);
            float r=Mathf.Lerp(1355,1175,h);
            float x=Mathf.Lerp(l,r,k);
            if (i<28) { x=1498+k*168; y=522+h*100; }
            if (i>=28 && i<48) { x=1030+k*276; y=535+h*58; }
            float phase=x*.047f + y*.105f + t*2.4f;
            float wave=Mathf.Sin(phase)+.65f*Mathf.Cos(x*.013f-y*.08f-t*1.7f);
            float flash=Mathf.Max(0,Mathf.Sin(phase*.6f+t*(1+k)+i*7.35f));
            float width=(3+21*Seed(i+30))*(.35f+flash)*(1+.42f*h);
            Color c=(x>930 && x<1140 && y<612) || x>1120 ? peach : sky;
            float alpha=.13f+flash*flash*.65f;
            if (flash<.05f) continue;
            var p=new Vector2(x+wave*(3+6*h),y+wave*1.8f);
            Stroke(p-Vector2.right*width*.55f,p,0,1+2*h,Alpha(c,alpha));
            Stroke(p,p+new Vector2(width*.55f,wave*.48f),1+2*h,0,Alpha(c,alpha*.85f));
            if (flash>.90f && i%9==0) Star(p.x,p.y,9,(flash-.9f)*8,c);
        }
        for(int i=0;i<3;i++)
        {
            var p=new Vector2(1100+i*39,526);
            for(int j=0;j<10;j++)
            {
                float a=Frac(t*1.4f+j*.33f+i*.75f);
                var q=p+new Vector2((j-4.5f)*a*3, a*(3+Seed(j)*6)-Mathf.Sin(a*Mathf.PI)*4);
                Stroke(q-Vector2.right*4*a,q+Vector2.right*5*a,1.9f,.5f,Alpha(sky,(1-a)*.8f));
            }
        }
        for(int i=0;i<4;i++)
        {
            float u=Frac(t*.24f+.25f*i);
            var center=new Vector2(875+75*i,611+26*i);
            float radius=6+54*u;
            Vector2 last=center+Vector2.right*radius;
            for(int j=1;j<=32;j++)
            {
                float a=j*Mathf.PI/16;
                var pt=center+new Vector2(radius*Mathf.Cos(a),radius*.14f*Mathf.Sin(a));
                Stroke(last,pt,1.25f,1.25f,Alpha(sky,.36f*Mathf.Sin(u*Mathf.PI)*Mathf.Abs(Mathf.Sin(a))));
                last=pt;
            }
        }
    }
    void Steam(float t, float x, float y, int offset)
    {
        for(int i=0;i<18;i++)
        {
            float s=Frac(t*.17f + i/18f + offset*.22f);
            float wind=108*s*s + 6*s*Mathf.Sin(2*t+offset-10*s);
            var p=new Vector2(x+wind, y-111*s+5*s*Mathf.Sin(i*4f+t));
            Halo(p,6+35*s,new Color(1,.90f,.80f),.21f*(1-s)*Mathf.Clamp01(23*s));
        }
    }
    void Birds(float t)
    {
        // The wings rotate about the shoulder, with the tips trailing the upstroke.
        float flight=Frac((t+1.7f)/18f);
        if (flight>.78f) return;
        for (int i=0;i<6;i++)
        {
            float k=t*(6.1f+i*.13f)+i*.9f;
            float x=765+flight*1410-i*28;
            float y=186+i%2*30+4*i-85*flight+Mathf.Sin(i*7+t*.83f)*9;
            float size=6+Seed(i)*6;
            var p=new Vector2(x,y+Mathf.Sin(k)*.9f);
            Color c=Alpha(night,Mathf.SmoothStep(0,.85f,(x-810)/95f));
            Stroke(p-Vector2.right*4,p+Vector2.right*4,2.8f,.4f,c);
            for(int dir=-1; dir<=1;dir+=2)
            {
                var shoulder=p+new Vector2(dir*size*.48f, size*(-.25f+.51f*Mathf.Sin(k)));
                var tip=p+new Vector2(dir*size, size*(.77f*Mathf.Sin(k-.6f)-.24f));
                Stroke(p,shoulder,2.1f,1.55f,c);
                Stroke(shoulder,tip,1.55f,0,c);
            }
        }
    }
    void Embers(float t)
    {
        for (int i=0;i<29;i++)
        {
            float s=Seed(i+16), k=t*(.58f+s*.44f)+i*4.7f;
            float x=515+452*Seed(i+98);
            float y=400+494*Seed(i+115);
            if (i<7) { x=76+540*s; y=724+180*Seed(i+58); }
            var p=new Vector2(x+41*Mathf.Sin(k*.7f)+10*Mathf.Cos(k*1.8f),y+28*Mathf.Cos(k*.82f));
            float a=Mathf.Clamp01(.28f+.68f*Mathf.Sin(k*1.65f));
            Halo(p,13+s*13,peach,a*.4f);
            Halo(p,4+s,peach,a);
            Halo(p,2.5f,new Color(1,1,.81f),a);
        }
    }
    void Leaves(float t)
    {
        for(int i=0;i<10;i++)
        {
            float u=Frac(t*(.074f+Seed(i)*.041f)+.1f*i);
            float k=i*16+u*17;
            float x=488+Seed(i+67)*519+u*193+Mathf.Sin(k)*49;
            var p=new Vector2(x, u*694-25+14*Mathf.Cos(k*1.6f));
            var axis=new Vector2(Mathf.Cos(k*.93f),Mathf.Sin(k*.93f))*(5+6*Seed(i+1));
            var across=new Vector2(axis.y,-axis.x)*(.12f+.29f*Mathf.Abs(Mathf.Sin(k*1.7f)));
            Color c=i%3==0 ? new Color(.93f,.58f,.19f) : new Color(.42f,.54f,.29f);
            float a=.94f*Mathf.Clamp01((1-u)*5);
            Quad(p-axis, p+across, p+axis,p-across,Alpha(c,a),Alpha(peach,a));
        }
    }
}

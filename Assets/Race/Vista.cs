using UnityEngine;
using Object = UnityEngine.Object;

namespace Starfall
{
    // A separate untimed composition shares the dungeon's actor, masonry and illumination.
    public sealed class Vista
    {
        readonly Transform root, hero,clock, motes;
        public Vista(Camera view)
        {
            root = Stage.Node("The observatory",null);
            view.orthographic=true;
            view.orthographicSize=4.15f;
            view.transform.rotation=Quaternion.Euler(17,0,0);
            view.transform.position = new Vector3(-view.orthographicSize*view.aspect*.426f,1.7f,0)-view.transform.forward*20;
            hero=Art.Create("mage",root);
            hero.localScale = Vector3.one*1.57f;
            hero.localRotation = Quaternion.Euler(0,213,0);
            var stone = new Stonework();
            for (int i=0; i<4; i++)
            {
                float width=5.24f+i*.5f;
                stone.Block(Vector3.down*i*.36f,width,width,i==3?6:.38f,i%2==0?"455874":"253850",.075f,0,26);
            }
            stone.Ring(Vector3.up*.01f,2.25f,.062f,Stage.Gold,48);
            stone.Ring(Vector3.up*.015f,2.05f,.038f,Stage.Mint,48);
            stone.Ring(Vector3.up*.02f,1.95f,.048f,Stage.Gold,6);
            stone.Ring(Vector3.up*.021f,1.05f,1.05f,"263552",24,0);
            stone.Attach(root);
            var rand=new System.Random(33);
            for (int i=0; i<28; i++)
            {
                float x=(float)rand.NextDouble()*26-16;
                float z=4+(float)rand.NextDouble()*12;
                if (Mathf.Abs(x)<3.25f) x+=(x<0?-4.1f:4.1f);
                var tr=Art.Create("pillar",root);
                tr.localPosition=new Vector3(x,-3.7f-z*.35f,z);
                tr.localScale=Vector3.one*(.8f+(float)rand.NextDouble()*1.7f);
            }
            for (int i=-1; i<=1; i+=2)
            {
                var bowl=Art.Create("brazier",root);
                bowl.localPosition=new Vector3(2.08f*i,0,.9f);
                bowl.localScale*=1.24f;
                for (int j=0; j<3; j++)
                {
                    var tr=Art.Create(j==1?"crystal":"fern",root);
                    tr.localPosition=new Vector3((2.22f-.44f*j)*i,0,-.64f-j*.71f);
                }
            }
            clock = Stage.Node("Heliograph",root,new Vector3(0,1.73f,2.5f));
            var sun = new Stonework();
            sun.Ring(Vector3.zero,2.55f,.024f,"FFD27A",72,1);
            sun.Ring(Vector3.zero,2.41f,.018f,"BB8758",72,.5f);
            sun.Ring(Vector3.zero,2.29f,.013f,"D18850",8,.65f);
            sun.Ring(Vector3.zero,2.17f,.014f,"D18850",8,.65f);
            for (int i=0; i<48; i++)
            {
                float a=i*7.5f;
                var p = Quaternion.Euler(0,a,0)*Vector3.forward*2.66f;
                sun.Block(p,i%6==0?.135f:.038f,i%6==0?.44f:.12f,.022f,"F9BE68",0,1,a);
            }
            sun.Attach(clock);
            motes=Stage.Node("Drifting embers",root);
            var dust = new Stonework();
            for (int i=0; i<175; i++)
            {
                var p=new Vector3((float)rand.NextDouble()*25-16,(float)rand.NextDouble()*11-5,4+(float)rand.NextDouble()*6);
                dust.Block(p,.032f,i%4==0?.14f:.04f,.058f,i%5==0?Stage.Mint:"FEC878",.008f,.9f,34);
            }
            dust.Attach(motes);
        }
        public void Update(float time)
        {
            Art.Animate(hero,time,0,0,0);
            clock.localRotation=Quaternion.Euler(-73,0,0)*Quaternion.Euler(0,time*2,0);
            motes.localPosition=Vector3.up*(.52f*Mathf.Sin(time*.43f));
        }
        public void Dispose()
        {
            root.gameObject.SetActive(false);
            Object.Destroy(root.gameObject);
        }
    }
}

using UnityEngine;

namespace Tonbi
{
    public static class CoastalLife
    {
        public static void Build(Transform world)
        {
            var rng = new System.Random(77);
            // A readable shoreline: sailing boats, surfers, buoys and traffic at different depths.
            for (int i = 0; i < 8; i++)
            {
                var k = new MeshKit();
                Color hull = i % 2 == 0 ? Color.white : new Color(.87f,.26f,.16f);
                k.Loft(new[] { new Ring(new Vector3(0,0,-3.2f),.05f,.05f,hull), new Ring(new Vector3(0,0,-2),.8f,.45f,hull), new Ring(new Vector3(0,.1f,1.7f),.72f,.4f,hull),new Ring(new Vector3(0,.1f,3.2f),.02f,.05f,hull) },1,10,Matrix4x4.identity);
                k.Box(new Vector3(0,4,0),new Vector3(.09f,8,.09f),new Color(.8f,.83f,.85f),Matrix4x4.identity);
                int a=k.V(new Vector3(.08f,1,.08f),Color.white),b=k.V(new Vector3(.08f,8,.08f),new Color(1,.97f,.84f)),c=k.V(new Vector3(.08f,1,3.8f),Color.white);
                k.Tri(a,b,c,Vector3.right); k.Tri(c,b,a,Vector3.left);
                var go=MeshKit.Make("Sailing yacht",world,k,TonbiMat.Lit(.4f));
                go.transform.position=new Vector3(-280+i*88,.3f,-130-(float)rng.NextDouble()*230);
                go.transform.rotation=Quaternion.Euler(0,i*31,0); go.AddComponent<CoastalDrift>().amplitude=.18f;
            }
            var life=new MeshKit();
            for(int i=0;i<22;i++)
            {
                Vector3 p=new Vector3(-185+(float)rng.NextDouble()*370,.12f,-54-(float)rng.NextDouble()*80);
                var xf=Matrix4x4.TRS(p,Quaternion.Euler(0,(float)rng.NextDouble()*100-50,0),Vector3.one);
                Color board=Color.HSVToRGB((float)rng.NextDouble(),.65f,.95f);
                life.Ellipsoid(Vector3.zero,new Vector3(.42f,.1f,1.75f),board,xf,4,10);
                life.Ellipsoid(new Vector3(0,.55f,0),new Vector3(.25f,.53f,.2f),new Color(.12f,.15f,.18f),xf,5,8);
                life.Ellipsoid(new Vector3(0,1.23f,0),Vector3.one*.23f,new Color(.77f,.51f,.33f),xf,5,8);
            }
            for(int i=0;i<11;i++)
            {
                Vector3 p=new Vector3(-220+i*44,.4f,-105);
                life.Ellipsoid(p,new Vector3(.55f,.65f,.55f),new Color(1,.56f,.12f),Matrix4x4.identity,5,8);
            }
            // cars are now detailed runtime vehicles (RoadLife / CarFactory)
            MeshKit.Make("Surfers buoys and coastal road",world,life,TonbiMat.Lit(.2f));
            var snag=new MeshKit(); Color bark=new Color(.35f,.27f,.2f);
            Vector3 q=CoastalPresentation.TitlePerch;
            snag.Loft(new[] {new Ring(new Vector3(q.x-2,0,q.z),.8f,.7f,bark),new Ring(q+new Vector3(-1,-4,0),.4f,.35f,bark),new Ring(q+new Vector3(0,-1,0),.25f,.22f,bark)},0,10,Matrix4x4.identity);
            snag.Loft(new[] {new Ring(q+new Vector3(-2,-1.1f,0),.19f,.19f,bark),new Ring(q+new Vector3(1.8f,-.9f,0),.11f,.11f,bark)},1,8,Matrix4x4.identity);
            MeshKit.Make("Weathered perch",world,snag,TonbiMat.Lit());
        }
    }
}

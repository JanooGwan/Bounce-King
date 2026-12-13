using System;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace Sky
{
    // One background quad, one opaque 3D mesh and one UI atlas. All objects and
    // mesh storage live for the scene lifetime, including across retries.
    sealed class UnityTemple : IDisposable
    {
        sealed class Batch : IDisposable
        {
            const MeshUpdateFlags Flags=MeshUpdateFlags.DontRecalculateBounds;
            readonly Bounds bounds=new Bounds(new Vector3(270,480,0),new Vector3(1800,2600,1800));
            readonly Mesh mesh;
            readonly Material material;
            readonly GameObject node;

            public Batch(string name, int vertexCount, int indexCount, int queue, Texture texture,bool opaque=false)
            {
                node=new GameObject(name);
                // Rotate from the game's right/down/near coordinates to Unity's axes.
                node.transform.rotation=Quaternion.Euler(180,0,0);
                mesh=new Mesh {name=name};
                mesh.MarkDynamic();
                var position=new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3);
                var color=new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.UNorm8,4);
                mesh.SetVertexBufferParams(vertexCount,position,color,
                        new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,2));
                mesh.SetIndexBufferParams(indexCount,IndexFormat.UInt16);
                mesh.subMeshCount=1;
                mesh.bounds=bounds;
                string shader=opaque?"Sky/TempleStone":"Sky/TempleInk";
                material=new Material(Resources.Load<Shader>(shader)) {renderQueue=queue};
                SetTexture(texture);
                node.AddComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=node.AddComponent<MeshRenderer>();
                renderer.sharedMaterial=material;
                renderer.shadowCastingMode=ShadowCastingMode.Off;
                renderer.receiveShadows=false;
                renderer.lightProbeUsage=LightProbeUsage.Off;
                renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
                renderer.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
            }

            public void SetTexture(Texture texture) { material.mainTexture=texture; }

            public void Upload<T>(T[] vertices,int count,ushort[] indices,int length) where T:struct
            {
                mesh.SetVertexBufferData(vertices,0,0,count,0,Flags);
                mesh.SetIndexBufferData(indices,0,0,length,Flags);
                mesh.SetSubMesh(0,new SubMeshDescriptor(0,length,MeshTopology.Triangles)
                    {bounds=bounds,vertexCount=count},Flags);
            }

            public void Dispose()
            {
                Object.Destroy(node);
                Object.Destroy(mesh);
                Object.Destroy(material);
            }
        }

        struct Ink
        {
            public Vector3 Position;
            public Color32 Tint;
            public Vector2 UV;
            public Ink(float x,float y,float u,float v,byte opacity)
            {
                Position=new Vector3(x,y,0);
                Tint=new Color32(255,255,255,opacity);
                UV=new Vector2(u,v);
            }
        }

        readonly Game game;
        readonly Temple scene=new Temple();
        readonly Ink[] quads=new Ink[4*128];
        readonly ushort[] triangles=new ushort[6*128];
        readonly Batch sky,stone,ui;
        readonly Texture2D[] views={Resources.Load<Texture2D>("Sky/TempleSkies"),Resources.Load<Texture2D>("Sky/TempleDusk")};
        readonly float du,dv;
        int count;
        readonly View view;
        public View View { get { return view; } }
        int lastWorld=-1;
        float lastScroll=-1;

        public UnityTemple(Game state)
        {
            game=state;
            var art=Resources.Load<Texture2D>("Sky/Art");
            du=1f/art.width;
            dv=1f/art.height;
            sky=new Batch("Temple | horizon",4,6,1000,views[0]);
            stone=new Batch("Temple | geometry",scene.Vertices.Length,scene.Indices.Length,2000,Resources.Load<Texture2D>("Sky/Relics"),true);
            ui=new Batch("Temple | HUD",quads.Length,triangles.Length,4000,art);
            view=new View(game,Resources.Load<TextAsset>("Sky/ArtIndex").text,Sprite);
            for(int i=0;i<128;i++)
            {
                int v=4*i,j=6*i;
                triangles[j]=(ushort)v;
                triangles[j+1]=triangles[j+3]=(ushort)(v+1);
                triangles[j+2]=triangles[j+5]=(ushort)(v+2);
                triangles[j+4]=(ushort)(v+3);
            }
        }

        void Quad(float x,float y,float w,float h,float u,float v,float uw,float vh,float alpha)
        {
            int i=4*count++;
            byte a=(byte)Mathf.RoundToInt(255*alpha);
            quads[i]=new Ink(x,y,u,v,a);
            quads[i+1]=new Ink(x+w,y,u+uw,v,a);
            quads[i+2]=new Ink(x,y+h,u,v-vh,a);
            quads[i+3]=new Ink(x+w,y+h,u+uw,v-vh,a);
        }

        void Sprite(Region src,float x,float y,float w,float h,float alpha)
        {
            int inset=src.Flat?4:0;
            Quad(x,y,w,h,(src.X+inset)*du,1-(src.Y+inset)*dv,
                (src.W-2*inset)*du,(src.H-2*inset)*dv,alpha);
        }

        public void Draw()
        {
            scene.Build(game);
            if(lastWorld!=game.World || lastScroll!=scene.Scroll)
            {
                if(lastWorld!=game.World) sky.SetTexture(views[game.World/3]);
                lastWorld=game.World;
                lastScroll=scene.Scroll;
                const float scale=1f/Temple.SkySize;
                count=0;
                Quad(0,0,540,960,Temple.SkyX(game.World)*scale,1-Temple.SkyY(scene.Scroll)*scale,
                    Temple.SkyWidth*scale,Temple.SkyHeight*scale,1);
                sky.Upload(quads,4,triangles,6);
            }
            stone.Upload(scene.Vertices,scene.VertexCount,scene.Indices,scene.IndexCount);
            count=0;
            view.Draw();
            view.MaskEdges();
            ui.Upload(quads,count*4,triangles,count*6);
        }

        public void Dispose()
        {
            ui.Dispose();
            stone.Dispose();
            sky.Dispose();
        }
    }
}

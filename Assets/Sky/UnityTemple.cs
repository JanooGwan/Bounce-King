using System;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace Sky
{
    // A single ordered ink atlas for paper, pencil strokes and controls. All objects and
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
            int lastCount=-1;

            public Batch(string name, int vertexCount, ushort[] indices, Texture texture)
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
                mesh.SetIndexBufferParams(indices.Length,IndexFormat.UInt16);
                // Every sprite uses the same pair of triangles for the life of the mesh.
                mesh.SetIndexBufferData(indices,0,0,indices.Length,Flags);
                mesh.subMeshCount=1;
                mesh.bounds=bounds;
                const string shader="Sky/TempleInk";
                material=new Material(Resources.Load<Shader>(shader)) {renderQueue=4000};
                material.mainTexture=texture;
                node.AddComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=node.AddComponent<MeshRenderer>();
                renderer.sharedMaterial=material;
                renderer.shadowCastingMode=ShadowCastingMode.Off;
                renderer.receiveShadows=false;
                renderer.lightProbeUsage=LightProbeUsage.Off;
                renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
                renderer.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
            }

            public void Upload(Ink[] vertices,int count)
            {
                mesh.SetVertexBufferData(vertices,0,0,count,0,Flags);
                if(lastCount==count) return;
                lastCount=count;
                mesh.SetSubMesh(0,new SubMeshDescriptor(0,count/4*6,MeshTopology.Triangles)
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

        readonly Ink[] quads=new Ink[4*128];
        readonly Batch ui;
        readonly float du,dv;
        int count;
        readonly View view;
        public View View { get { return view; } }

        public UnityTemple(Game state)
        {
            var art=Resources.Load<Texture2D>("Sky/Art");
            du=1f/art.width;
            dv=1f/art.height;
            var triangles=new ushort[6*128];
            view=new View(state,Resources.Load<TextAsset>("Sky/ArtIndex").text,Sprite);
            for(int i=0;i<128;i++)
            {
                int v=4*i,j=6*i;
                triangles[j]=(ushort)v;
                triangles[j+1]=triangles[j+3]=(ushort)(v+1);
                triangles[j+2]=triangles[j+5]=(ushort)(v+2);
                triangles[j+4]=(ushort)(v+3);
            }
            ui=new Batch("Notebook",quads.Length,triangles,art);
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
            count=0;
            view.Draw();
            view.MaskEdges();
            ui.Upload(quads,count*4);
        }

        public void Dispose()
        {
            ui.Dispose();
        }
    }
}

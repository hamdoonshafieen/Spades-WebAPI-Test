using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Spades.Runtime
{
    // Artwork uses centred, upward-positive coordinates. UI Toolkit uses a top-left origin.
    internal sealed class ArtMesh
    {
        private readonly List<Vertex> vertices = new List<Vertex>(512);
        private readonly List<ushort> indices = new List<ushort>(900);
        public int currentVertCount => vertices.Count;
        public void Clear() { vertices.Clear(); indices.Clear(); }
        public void AddVert(Vector2 p,Color32 color,Vector2 uv)
        {
            vertices.Add(new Vertex {position=new Vector3(p.x,-p.y,Vertex.nearZ),tint=color,uv=uv});
        }
        public void AddTriangle(int a,int b,int c)
        {
            var p = vertices[a].position;
            var u = vertices[b].position-p;
            var v = vertices[c].position-p;
            if (u.x*v.y < u.y*v.x) (b,c) = (c,b);
            indices.Add((ushort)a);
            indices.Add((ushort)b);
            indices.Add((ushort)c);
        }
        public void Enlarge(int start,Vector2 center,float factor)
        {
            Vector3 pivot = new Vector3(center.x,-center.y,Vertex.nearZ);
            for (int i=start;i<vertices.Count;i++)
            {
                var v = vertices[i];
                v.position = pivot+(v.position-pivot)*factor;
                vertices[i] = v;
            }
        }
        public void Draw(MeshGenerationContext context)
        {
            if (indices.Count==0) return;
            // Button padding offsets the label only. Artwork fills the entire element.
            Vector3 origin = context.visualElement.layout.size*.5f;
            var data = context.Allocate(vertices.Count,indices.Count);
            foreach (var item in vertices)
            {
                var v = item;
                v.position += origin;
                data.SetNextVertex(v);
            }
            foreach (ushort index in indices) data.SetNextIndex(index);
        }
    }
}

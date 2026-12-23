"""Preserve high-interest baked frames, then render the same vertices on the Unity stage."""
from studio import *

snapshots="""
        string label = lines[k].Split(',')[0]+"-"+lines[k].Split(',')[1];
        if ((args[0]+"/"+label) is "Fine/26-Death-388" or "MotionBake/26-Death-255" or
            "Fine/26-Death-179" or "Fine/26-Death-199" or "Fine/21-Crosswind-20" or
            "Unity/Crosswind-1-27" or "Unity/Twin Slash A-4-9" or "Live/Crosswind-444" or
            "Ground/Base9-26" or "Stops/Stop-3-278" or "Stops/Stop-31-283")
        {
            using var dst = File.Open(Path.Combine(dir,args[0]+"-"+label+".pose"),FileMode.CreateNew);
            dst.Write(System.Runtime.InteropServices.MemoryMarshal.AsBytes(points.AsSpan()));
        }
"""

render="""
            var meshes = new System.Collections.Generic.List<Mesh>();
            var skin = body.GetComponentInChildren<SkinnedMeshRenderer>();
            var filters = body.GetComponentsInChildren<MeshFilter>()
                .Where(f => f.name == "WarFan.l" || f.name == "WarFan.r").OrderBy(f => f.name).ToArray();
            if (filters.Length != 2) throw new InvalidDataException();
            var parts = new[]{skin.sharedMesh,filters[0].sharedMesh,filters[1].sharedMesh};
            foreach (var r in body.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            body.transform.localRotation = Quaternion.identity;
            foreach (var part in parts)
            {
                var sample = new GameObject("Baked");
                sample.transform.SetParent(body.transform, false);
                sample.layer = skin.gameObject.layer;
                var mesh = Object.Instantiate(part);
                meshes.Add(mesh);
                sample.AddComponent<MeshFilter>().sharedMesh = mesh;
                sample.AddComponent<MeshRenderer>().sharedMaterial = skin.sharedMaterial;
            }
"""
shoot="""
            foreach (var r in stage.GetComponentsInChildren<Renderer>(true))
                if (!r.transform.IsChildOf(body.transform)) r.enabled = false;
            var frontPosition = camera.transform.position;
            var frontRotation = camera.transform.rotation;
            foreach (var file in Directory.GetFiles(Path.Combine(Path.GetDirectoryName(folder),"Geometry"),"*.pose"))
            {
                using var reader = new BinaryReader(File.OpenRead(file));
                foreach (var mesh in meshes)
                {
                    var v = new Vector3[mesh.vertexCount];
                    for (int i=0;i<v.Length;i++)
                        v[i] = new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                    mesh.vertices = v;
                    mesh.RecalculateNormals();
                    mesh.RecalculateBounds();
                    if (mesh != meshes[0]) reader.ReadBytes(48);
                }
                if (reader.BaseStream.Length-reader.BaseStream.Position != 40*12) throw new InvalidDataException();
                var key = Path.GetFileNameWithoutExtension(file);
                camera.orthographic = true;
                camera.orthographicSize = key.Contains("Death") ? 2.40f : 1.56f;
                camera.transform.SetPositionAndRotation(frontPosition,frontRotation);
                foreach (int yaw in new[]{0,90,270})
                {
                    body.transform.localRotation = Quaternion.Euler(0,yaw,0);
                    Frame(key+"-"+yaw);
                }
                body.transform.localRotation = Quaternion.identity;
                camera.orthographic = false;
                camera.fieldOfView = 60f;
                camera.transform.rotation = Quaternion.Euler(57,0,0);
                camera.transform.position = body.transform.position - camera.transform.forward * 16;
                Frame(key+"-pitch");
            }
"""

def install_poses():
    ready()
    p='Editor/DA08Studio.cs'
    s=source(p).replace('new[] { "Ranger", "Beastmaster", "Dervish" }','new[] { "Dervish" }')
    s=s[:s.index('var anim = body')]+apply('body')+render+s[s.index('camera.orthographic ='):]
    s=s[:s.index('foreach (bool armed')]+shoot+s[s.index('Object.DestroyImmediate(image);'):]
    (assets/p).write_text(s)

if __name__=='__main__':
    if 'repeat' in sys.argv:
        camera = assets/'Editor/DA08Studio.cs'
        assert (out/'Parked').exists() and not camera.exists()
        install_poses()
        run('StudioWider','DA08Studio.Run',minimum=115)
        for p in (camera, camera.with_suffix('.cs.meta')):
            p.rename(out/'Parked'/('Wider-'+p.name))
    else:
        install_poses()
        run('StudioPoses','DA08Studio.Run',minimum=115)

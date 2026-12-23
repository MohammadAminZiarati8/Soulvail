"""Adapt archived DA08 camera and import probes in the B02 project only."""
from lane import *

archive=root/'Builds/DA08/IntegratedHarness.zip'
def adapt(s):
    return s.replace('DA08.marker','B02.owner').replace('"Builds", "DA08"','"Builds", "B02"').replace('"Lane"','"Project"').replace('DA08_LABEL','B02_LABEL').replace('DA08_OUT','B02_OUT')

def source(name):
    with zipfile.ZipFile(archive) as z:
        return adapt(z.read(name).decode())

def apply(body):
    return body+'.GetComponent<Soulvail.Game.Views.PathLookView>().Apply(UnityEditor.AssetDatabase.LoadAssetAtPath<Soulvail.Game.Authoring.PathLook>("Assets/_Project/Data/Paths/BladedancerLook.asset"), false);'

def install():
    ready()
    p='Editor/DA06Audit.cs'
    s=source(p).replace('Dervish/Dervish.fbx','Dervish/Bladedancer.fbx').replace('Dervish/WarFan.fbx','Dervish/BladedancerFan.fbx')
    s=s.replace('M_Dervish.mat','M_Bladedancer.mat').replace('T_Dervish_Albedo','T_Bladedancer_Albedo')
    (assets/p).write_text(s)
    p='Editor/DA08Studio.cs'
    s=source(p).replace('var body = view.Body;', 'var body = view.Body; if (name == "Dervish") '+apply('body'))
    # Ranger's bow is skinned. Toggle its frozen sample after baking.
    s=s.replace('skin.enabled = false;', '''int propIndex = Array.IndexOf(props, skin);
            if (propIndex >= 0) props[propIndex] = sample.GetComponent<MeshRenderer>();
            skin.enabled = false;''')
    details="""
        if (name == "Dervish")
        {
            body.transform.localRotation = Quaternion.identity;
            foreach (var prop in props) prop.enabled = true;
            void Detail(string key, Vector3 center, Vector3 toward, Vector3 up, float size)
            {
                camera.orthographicSize = size;
                camera.transform.position = center + toward*4;
                camera.transform.rotation = Quaternion.LookRotation(-toward, up);
                Frame(key);
            }
            Detail("crown", body.transform.position + Vector3.up*1.41f, Vector3.forward, Vector3.up, .64f);
            Detail("wrap", body.transform.position + Vector3.up*.63f, Vector3.forward, Vector3.up, .60f);
            foreach (var prop in props)
            {
                var t = prop.transform;
                foreach (int side in new[]{1,-1})
                {
                    Detail(t.name+"-grip"+side, t.position, t.up*side, -t.right, .18f);
                    Detail(t.name+"-face"+side, t.position-t.right*.20f, t.up*side, -t.right, .49f);
                }
            }
            foreach (var r in body.GetComponentsInChildren<Renderer>())
                r.enabled = r == props[0];
            var blade = props[0].transform;
            foreach (int side in new[]{1,-1})
                Detail("fan"+side, blade.position-blade.right*.22f, blade.up*side, -blade.right, .49f);
            // Turn only the isolated display prop over under the same key light.
            var normal = blade.up;
            blade.Rotate(Vector3.right, 180f, Space.Self);
            Detail("reverse", blade.position-blade.right*.22f, normal, -blade.right, .49f);
        }
"""
    (assets/p).write_text(s.replace('Object.DestroyImmediate(image);',details+'Object.DestroyImmediate(image);'))
    p='Editor/DA08Stage.cs'
    s=source(p).replace('var anim = view.Body','if (name == "Dervish") '+apply('view.Body')+' var anim = view.Body').replace('label == "Approved"','label.StartsWith("Approved")')
    s=s.replace('File.WriteAllBytes(Portrait, image);','if (!File.ReadAllBytes(Portrait).SequenceEqual(image)) throw new InvalidDataException();')
    (assets/p).write_text(s)
    p='Tests/Game/Presentation/HeroesTabTests.cs'
    s=adapt((root/'Tools/DA08/Menu.inc').read_text()).replace('var anim = _preview.Body',apply('_preview.Body')+' var anim = _preview.Body')
    (assets/p).write_text((root/'Assets/_Project'/p).read_text().rstrip()[:-1]+s+'}\n')

if __name__=='__main__':
    install()
    for label in sys.argv[1:]:
        if label.startswith('Studio'):run(label,'DA08Studio.Run')
        elif label.startswith('Approved'):run(label,'DA08Stage.Run')
        elif label.startswith('Menu'):run(label,'EditMode','DA08Menu')
        else:run(label,'DA06Audit.Run')

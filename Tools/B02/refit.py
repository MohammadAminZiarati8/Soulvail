"""Cache the BVH partition only. Every bound, triangle and distance is recomputed per pose."""
def refit(s):
    s=s.replace('var reports = new string[lines.Length];','''var reports = new string[lines.Length];
using var workers = new ThreadLocal<Dictionary<string,Node>>(() => new Dictionary<string,Node>());''')
    s=s.replace('var trees = new Dictionary<string, Node>();','var trees = workers.Value!;')
    s=s.replace('node = new Node(parts[name].Select(i => triangles[i / 3]).ToArray(), 0, parts[name].Count);',
                '''node = new Node(parts[name].Select(i => i / 3).ToArray(), triangles, 0, parts[name].Count);
            node.Refit(triangles,k);''')
    s=s.replace('private readonly V _min, _max;', 'private V _min, _max;')
    s=s.replace('private readonly Tri _tri;', 'private Tri _tri; private readonly int _index; private int _frame = -1;')
    s=s.replace('public Node(Tri[] arr, int start, int n)','public Node(int[] arr, Tri[] tris, int start, int n)')
    s=s.replace('_tri = arr[start];','_index = arr[start]; _tri = tris[_index];')
    s=s.replace('arr[i].Min','tris[arr[i]].Min').replace('arr[i].Max','tris[arr[i]].Max')
    s=s.replace('Comparer<Tri>.Create((a, b) => a.Center[axis].CompareTo(b.Center[axis]))',
                'Comparer<int>.Create((a, b) => tris[a].Center[axis].CompareTo(tris[b].Center[axis]))')
    s=s.replace('new(arr, start','new(arr, tris, start')
    s=s.replace('private float Gap(Node o)', '''public void Refit(Tri[] tris, int frame)
    {
        if (_frame == frame) return;
        _frame = frame;
        if (_n == 1)
        {
            _tri = tris[_index];
            _min = _tri.Min;
            _max = _tri.Max;
            return;
        }
        _a!.Refit(tris,frame);
        _b!.Refit(tris,frame);
        _min = V.Min(_a._min,_b._min);
        _max = V.Max(_a._max,_b._max);
    }
    private float Gap(Node o)''')
    return '#nullable enable\n'+s

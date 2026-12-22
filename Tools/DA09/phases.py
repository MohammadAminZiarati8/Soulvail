"""Print the release phases from the ordinary steerable Glide test in one isolated run."""
from jobs import *

check()
assert not control() and not (lane/'DA09.marker').exists()
p=assets/'Tests/PlayMode/DervishMotionTests.cs'
original=p.read_bytes()
assert original==(root/p.relative_to(lane)).read_bytes()
target=b'Assert.That(phases.Count, Is.EqualTo(3));'
assert original.count(target)==1
probe=original.replace(target,target+b'\n        TestContext.WriteLine("Glide phases " + string.Join(",", phases));')
try:
    p.write_bytes(probe)
    run('DA09Phases','PlayMode','DervishMotionTests.TakeoffFlightAndLanding_EachReleaseOverSteerableLegs',minimum=205)
    case=ET.parse(out/'DA09Phases.xml').find('.//test-case')
    assert case.get('result')=='Passed'
    print(case.findtext('output'))
finally:
    ready()
    assert p.read_bytes()==probe
    p.write_bytes(original)
    check()

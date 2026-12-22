"""Temporary negative and late edge samples for DA08. Use from the staged review lane."""
from resume import root,src,assets,marker,sha,space,out
import sys
space(1.1)
play=assets/'Tests/PlayMode'
p=play/'LifecycleDA08.cs'
assert not p.exists()
s=(play/'GalleryDA08.cs').read_text().replace('GalleryDA08','LifecycleDA08').rstrip()[:-1]
s=s.replace('            Frames(15);\n            Assert.That(contacts', '''            if (i == 0)
            {
                Frames(8);
                yield return Capture("Launch200");
                Frames(7);
            }
            else
                Frames(15);
            Assert.That(contacts''')
s=s.replace('                yield return Capture(i == 0 ? "Impact" : "TwinImpact");','''                yield return Capture(i == 0 ? "Impact" : "TwinImpact");
                if (i == 0)
                {
                    Frames(2);
                    yield return Capture("Launch350");
                }''')
assert 'Launch200' in s
p.write_text(s+(src/'Reset.inc').read_text()+'}\n',newline='\n')

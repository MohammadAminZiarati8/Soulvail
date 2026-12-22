"""The default hero has a disabled selection button. Keep the menu and Run assertions."""
from review import root,out,lane,assets,marker,space,sha
assert marker.read_text()==str(root)
space(1.0)
p=assets/'Tests/PlayMode/LineupDA08.cs'
assert sha(p)=='1757b539af80c03379c19e6e7cf25450f9780212be37ddd0e7c9950eaf898d08'
driver=p.parent/'Support/AxeMasterCampaignDriver.cs'
assert sha(driver)==sha(root/driver.relative_to(lane))
q=driver.with_name('LineupDriverDA08.cs')
assert not q.exists()
code=driver.read_text().replace('AxeMasterCampaignDriver','LineupDriverDA08')
code=code.replace('        Click<HeroDetailCard>(Read<HeroesTabPresenter, HeroDetailCard>(heroes, "_detailCard"),\n            "_cta", $"select {hero}");',
    '''        if (menu.SelectedCharacter != hero)
            Click<HeroDetailCard>(Read<HeroesTabPresenter, HeroDetailCard>(heroes, "_detailCard"),
                "_cta", $"select {hero}");''')
assert 'if (menu.SelectedCharacter != hero)' in code
q.write_text(code,newline='\n')
p.write_text(p.read_text().replace('AxeMasterCampaignDriver','LineupDriverDA08').replace('    private bool _blocked;\n','').replace('        _blocked = false;\n',''),newline='\n')

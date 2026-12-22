"""Reproduce the Windows replacement issue in isolation, then rerun the entire EditMode suite."""
from jobs import *

if __name__=='__main__':
    check()
    assert not control() and not (lane/'DA09.marker').exists()
    for label,filters in [
        ('DA09RewardAgain',['AxeMasterRewardTests.QuitKeepsContinue_VictorySettlesOnce_ReplayDoesNotRepeatUnlock']),
        ('DA09FileAgain',['LocalJsonSaveStoreTests.Store_RoundTripsClaimed','LocalJsonSaveStoreTests.Store_SaveReplaces']),
        ('DA09EditAgain',[])]:
        check()
        run(label,'EditMode',*filters,minimum=190)

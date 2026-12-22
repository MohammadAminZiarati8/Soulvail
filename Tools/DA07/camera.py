"""Camera instrumentation exclusively in the disposable project."""
from lane import *
def instrument(tag):
    ready()
    code=(root/stage.art/'Tests/PlayMode/DervishVisualTests.cs').read_text()
    code=code[:code.index('    private IEnumerator Capture')].replace('DervishVisualTests','DA07PlayTests')
    original=(src.parent/'DA06/Camera.inc').read_text()
    start=original[:original.index('        try\n        {\n            _warning.Bind')]
    start=start.replace('AttackReview([Values','MotionReview([Values').replace('string mode)','string mode, [Values(false, true)] bool air)')
    start=start.replace('        Aim();','''        Aim();
        mode += air ? "-air" : "-ground";''')
    start=start.replace('cam.fieldOfView}\\n','cam.fieldOfView},{_animator.GetLayerWeight(2):R},{_animator.GetLayerWeight(5):R},{_animator.GetLayerWeight(6):R},{State.HasGlideProtection},{_outline.enabled},{_pose.DeathAge:R},{_pose.transform.localEulerAngles.y:R},{State.WindBarrierRemaining:R},{_batch.vertexCount},{_pose.transform.Find("Glide Shadow").GetComponent<SpriteRenderer>().enabled}\\n')
    code+=original.rstrip()[:-1]
    code+=start+(src/'Camera.inc').read_text()
    (lane/stage.art/'Tests/PlayMode/DA07PlayTests.cs').write_text(code,newline='\n')

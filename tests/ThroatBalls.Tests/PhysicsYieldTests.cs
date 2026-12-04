using ThroatBalls.Logic;
using Xunit;

namespace ThroatBalls.Tests
{
    /// <summary>
    /// A stunned man reacts to physics like any NPC (v0.8.5, headset 2026-12-04: "When an enemy is stunned by throat or
    /// groin, I can no longer throw / grab / physically push him. He stands there like a stone, and even when I ram him
    /// away, the upper body collides and turns away correctly, only to warp back"). The knock-out stops every brain
    /// module (SkillDiscombobulate.BrainToggle); the game's push (BrainModuleHitReaction.OnDamage), its throw
    /// (BrainModuleGrabbed.OnUngrab) and its grab rules live in two of them, and the mod's own stand-still wrote over the
    /// grab's step (HandleRagdoll moveStep: Creature.UpdateStep) every frame.
    /// </summary>
    public class PhysicsYieldTests
    {
        [Fact]
        public void A_man_nobody_holds_is_kept_still()
        {
            Assert.True(PhysicsYield.HoldStill(grabbed: false, tkGrabbed: false));
        }

        [Fact]
        public void A_hand_grab_steps_him()
        {
            Assert.False(PhysicsYield.HoldStill(grabbed: true, tkGrabbed: false));
        }

        [Fact]
        public void A_telekinesis_grab_steps_him()
        {
            Assert.False(PhysicsYield.HoldStill(grabbed: false, tkGrabbed: true));
        }

        [Fact]
        public void Both_grabs_step_him()
        {
            Assert.False(PhysicsYield.HoldStill(grabbed: true, tkGrabbed: true));
        }

        [Fact]
        public void The_knock_out_hooks_the_modules_on()
        {
            Assert.Equal(ModuleStep.Hook, PhysicsYield.Modules(hooked: false, brainOffByMod: true));
        }

        [Fact]
        public void Hooked_modules_stay_while_the_brain_is_off()
        {
            Assert.Equal(ModuleStep.None, PhysicsYield.Modules(hooked: true, brainOffByMod: true));
        }

        [Fact]
        public void The_wake_unhooks_them()
        {
            Assert.Equal(ModuleStep.Unhook, PhysicsYield.Modules(hooked: true, brainOffByMod: false));
        }

        [Fact]
        public void A_brain_the_mod_did_not_turn_off_gets_nothing()
        {
            // Refusal: a brain already off (someone else's stun) or never turned off by the mod.
            Assert.Equal(ModuleStep.None, PhysicsYield.Modules(hooked: false, brainOffByMod: false));
        }

        [Fact]
        public void The_grab_is_refreshed_after_the_wake_while_he_is_held()
        {
            Assert.True(PhysicsYield.RefreshGrab(grabbed: true, tkGrabbed: false));
            Assert.True(PhysicsYield.RefreshGrab(grabbed: false, tkGrabbed: true));
            Assert.True(PhysicsYield.RefreshGrab(grabbed: true, tkGrabbed: true));
        }

        [Fact]
        public void Not_held_needs_no_refresh()
        {
            // Refresh of a man nobody holds runs the game's StopGrab, which also stops his walking.
            Assert.False(PhysicsYield.RefreshGrab(grabbed: false, tkGrabbed: false));
        }

        [Fact]
        public void Knock_out_then_wake_hooks_once_and_unhooks_once()
        {
            var hooked = false;
            var hooks = 0;
            var unhooks = 0;
            void Sync(bool brainOff)
            {
                switch (PhysicsYield.Modules(hooked, brainOff))
                {
                    case ModuleStep.Hook:
                        hooks++;
                        hooked = true;
                        break;
                    case ModuleStep.Unhook:
                        unhooks++;
                        hooked = false;
                        break;
                }
            }

            Sync(true);
            // A second reaction while he still reacts (throat, then groin): the brain stays off, nothing again.
            Sync(true);
            Sync(false);
            // The delayed wake after the stun's end clip finds nothing left to do.
            Sync(false);
            Assert.Equal(1, hooks);
            Assert.Equal(1, unhooks);
            Assert.False(hooked);
        }

        [Fact]
        public void Death_without_a_wake_still_unhooks()
        {
            // The game's Brain.Stop leaves a stopped brain's modules alone (BrainData.Stop runs only while active), so
            // the hooks the mod put back must come off with the mod, or a pooled NPC is pushed twice on his next life.
            var hooked = PhysicsYield.Modules(hooked: false, brainOffByMod: true) == ModuleStep.Hook;
            Assert.True(hooked);
            Assert.Equal(ModuleStep.Unhook, PhysicsYield.Modules(hooked, brainOffByMod: false));
        }
    }
}

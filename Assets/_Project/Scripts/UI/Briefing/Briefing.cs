using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Briefings
{
    // Owns step navigation and input. The host supplies its practice clock and targets.
    public abstract class Briefing
    {
        readonly BriefingContent content;
        readonly Action finish, cancel;
        readonly string finishLabel;
        readonly bool help;
        readonly bool priorModal;
        int index, openedFrame=-1;
        double openedAt;
        bool completed, disposed, demonstrating;
        float feedbackRemaining;
        protected TutorialView View { get; }
        protected BriefingContent.Step Step => content.steps[index];
        protected bool Demonstrating => demonstrating;
        bool Trying => Step.kind == BriefingContent.Kind.Try && !completed;

        protected Briefing(BriefingContent content, TutorialView view, string finishLabel,
            bool help, Action finish, Action cancel)
        {
            this.content=content;
            View=view;
            this.finishLabel=finishLabel;
            this.help=help;
            this.finish=finish;
            this.cancel=cancel;
            priorModal=GameplayState.ModalOpen;
            GameplayState.ModalOpen=true;
        }

        // A placement exercise can own Tab and cancel a held piece before exiting.
        protected virtual bool UsesTab => false;
        protected virtual bool CancelAction() => false;
        protected abstract void PrepareStep();
        protected abstract void Practice(float dt, Keyboard keys);
        protected abstract void CleanUp();
        protected void Begin() => Open(0);

        void Open(int next, bool demo=false)
        {
            if (disposed || openedFrame==Time.frameCount) return;
            index=next;
            completed=false;
            feedbackRemaining=0;
            demonstrating=demo;
            PrepareStep();
            Refresh();
        }

        void Refresh()
        {
            openedFrame=Time.frameCount;
            openedAt=Time.realtimeSinceStartupAsDouble;
            bool ready=Step.kind==BriefingContent.Kind.Ready;
            string main=ready?finishLabel:Trying?"Show me":completed?"Continue":"Next";
            View.Controls(index,Trying,main,Advance,
                completed || demonstrating ? () => Open(index) : null,
                index>0 ? () => Open(index-1) : null,Cancel,
                !help && !ready ? () => Open(content.steps.Length-1) : null,help);
        }

        protected void Succeed()
        {
            completed=true;
            // A demonstration waits for the player to choose whether to try it themselves.
            feedbackRemaining=demonstrating?0:1.8f;
            demonstrating=false;
            Refresh();
        }

        void Advance()
        {
            if (disposed || Time.frameCount==openedFrame) return;
            if (Trying) Open(index,true);
            else if (Step.kind==BriefingContent.Kind.Ready)
            {
                // The last Next and the paid start occupy the same position.
                if (Time.realtimeSinceStartupAsDouble-openedAt < .3) return;
                Dispose();
                finish();
            }
            else Open(index+1);
        }

        void Cancel()
        {
            if (disposed || Time.frameCount==openedFrame) return;
            Dispose();
            cancel();
        }

        public void Suspend()
        {
            CancelAction();
            View.ReleasePointer();
        }

        public void Tick()
        {
            if (disposed || GameplayState.Transitioning || Time.frameCount==openedFrame) return;
            var keys=Keyboard.current;
            if (keys!=null)
            {
                if (keys.escapeKey.wasPressedThisFrame) { if (!CancelAction()) Cancel(); return; }
                if (completed && keys.anyKey.wasPressedThisFrame) feedbackRemaining=0;
                bool navigate=!Trying || !View.InExercise;
                if (keys.tabKey.wasPressedThisFrame && (navigate || keys.shiftKey.isPressed || !UsesTab))
                {
                    if (!navigate) CancelAction();
                    View.Move(keys.shiftKey.isPressed?-1:1,Trying);
                    return;
                }
                else if (navigate && (keys.rightArrowKey.wasPressedThisFrame || keys.downArrowKey.wasPressedThisFrame)) View.Move(1,Trying);
                else if (navigate && (keys.leftArrowKey.wasPressedThisFrame || keys.upArrowKey.wasPressedThisFrame)) View.Move(-1,Trying);
                if (navigate && (keys.enterKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame))
                {
                    View.Confirm();
                    return;
                }
            }
            float dt=Mathf.Min(.05f,Time.unscaledDeltaTime);
            if (feedbackRemaining>0 && (feedbackRemaining-=dt)<=0)
            {
                Open(index+1);
                return;
            }
            Practice(dt, View.InExercise?keys:null);
            View.ClearPress();
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed=true;
            GameplayState.ModalOpen=priorModal;
            View.Dispose();
            CleanUp();
        }
    }
}

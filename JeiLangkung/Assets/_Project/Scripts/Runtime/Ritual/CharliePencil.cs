using UnityEngine;

namespace JeiLangkung.Ritual
{
    /// <summary>
    /// Gerak pensil atas Charlie Charlie di meja Figma. Pensil bertumpu di atas pensil bawah dan digerakkan pegas menuju sudut
    /// sasaran, jadi geraknya punya kelembaman: ragu dan bergetar, merayap pelan ke jawaban yang salah, berhenti, lalu berayun
    /// ke jawaban, sedikit melewatinya, dan diam. Sudut diukur dari garis tegak, positif searah jarum jam.
    /// </summary>
    public sealed class CharliePencil
    {
        /// <summary>Kertas Figma: YA di kanan atas dan kiri bawah, TIDAK di kiri atas dan kanan bawah.</summary>
        public const float YaAngle = Mathf.PI / 4, TidakAngle = -Mathf.PI / 4;
        private const float CreepStiffness = 12, SwingStiffness = 70, Damping = .42f;
        private float rest, from, turn;
        private int question = -1;
        private bool pencilYaStarted;

        public float Angle { get; private set; }
        public float Velocity { get; private set; }

        public void Reset()
        {
            Angle = Velocity = rest = from = turn = 0;
            question = -1;
            pencilYaStarted = false;
        }

        public void Update(RitualFlow flow, float time, float deltaTime)
        {
            RitualStep step = flow.Step;
            bool asked = flow.Stage == RitualStage.Playing && step.kind == RitualStepKind.Question && flow.Phase != QuestionPhase.Waiting;
            bool writing = flow.Stage == RitualStage.Playing && step.kind == RitualStepKind.Write && flow.Phase == QuestionPhase.Answering;
            float pencilYa = flow.SignAge(RitualSign.PencilYa);
            float target, stiffness = CreepStiffness;
            if (pencilYa >= 0 && !asked)
            {
                if (!pencilYaStarted)
                {
                    pencilYaStarted = true;
                    Plan(YaAngle);
                }
                target = Travel(Mathf.Clamp01(pencilYa / 2.2f), time, out stiffness);
                if (pencilYa >= 2.2f) rest = from + turn;
            }
            else if (asked)
            {
                if (question != flow.StepIndex)
                {
                    question = flow.StepIndex;
                    Plan(step.answer == RitualAnswer.Ya ? YaAngle : TidakAngle);
                }
                target = Travel(flow.PencilTravel, time, out stiffness);
                if (flow.Phase == QuestionPhase.Answered) rest = from + turn;
            }
            else
            {
                target = rest + (Mathf.PerlinNoise(time * 1.3f, 2) - .5f) * .02f + (writing ? (Mathf.PerlinNoise(time * 18, 8) - .5f) * .12f : 0);
            }
            Spring(target, stiffness, deltaTime);
        }

        private void Plan(float target)
        {
            from = rest;
            // Pensil simetris: putaran setengah lingkaran menunjuk kotak yang sama, jadi ambil putaran terpendek.
            turn = Mathf.Repeat(target - from + Mathf.PI / 2, Mathf.PI) - Mathf.PI / 2;
            if (Mathf.Abs(turn) < .1f) turn = Mathf.PI;
        }

        private float Travel(float travel, float time, out float stiffness)
        {
            float answer = from + turn;
            float wrong = answer + (turn < 0 ? 1 : -1) * Mathf.PI / 2;
            float creepEnd = Mathf.Lerp(from, wrong, .55f);
            float tremble = (Mathf.PerlinNoise(time * 9, 4) - .5f) * .09f;
            stiffness = CreepStiffness;
            if (travel < .18f) return from + tremble;
            if (travel < .5f) return Mathf.Lerp(from, creepEnd, Mathf.SmoothStep(0, 1, (travel - .18f) / .32f)) + tremble * .6f;
            if (travel < .6f) return creepEnd + tremble;
            stiffness = SwingStiffness;
            return Mathf.Lerp(creepEnd, answer, Mathf.SmoothStep(0, 1, Mathf.Clamp01((travel - .6f) / .14f)));
        }

        private void Spring(float target, float stiffness, float deltaTime)
        {
            if (deltaTime <= 0)
            {
                Angle = target;
                Velocity = 0;
                return;
            }
            float damping = 2 * Damping * Mathf.Sqrt(stiffness), dt = Mathf.Min(deltaTime, .1f);
            int steps = Mathf.CeilToInt(dt / (1 / 240f));
            float h = dt / steps, angle = Angle, velocity = Velocity;
            for (int i = 0; i < steps; i++)
            {
                velocity += (stiffness * (target - angle) - damping * velocity) * h;
                angle += velocity * h;
            }
            Angle = angle;
            Velocity = velocity;
        }
    }
}

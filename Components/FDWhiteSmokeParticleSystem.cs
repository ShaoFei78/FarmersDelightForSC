using System;
using Engine;
using Engine.Graphics;

namespace Game {
    /// <summary>One slow, soft white smoke puff.</summary>
    public class FDWhiteSmokeParticle : Particle {
        public float Time;
        public float Duration;
        public Vector3 Velocity;
    }

    /// <summary>
    /// Low-frequency white smoke that drifts upward slowly. Uses the game's
    /// soft smoke texture instead of the fire texture of SmokeTrailParticleSystem.
    /// </summary>
    public class FDWhiteSmokeParticleSystem : ParticleSystem<FDWhiteSmokeParticle> {
        readonly Random m_random = new();
        float m_time;

        public FDWhiteSmokeParticleSystem(Vector3 position, int count = 5) : base(count) {
            Texture = ContentManager.Get<Texture2D>("Textures/GunSmokeParticle");
            TextureSlotsCount = 3;
            for (int i = 0; i < count; i++) {
                FDWhiteSmokeParticle particle = Particles[i];
                particle.IsActive = true;
                particle.Position = position + new Vector3(
                    m_random.Float(-0.14f, 0.14f),
                    m_random.Float(0f, 0.06f),
                    m_random.Float(-0.14f, 0.14f)
                );
                particle.Velocity = new Vector3(
                    m_random.Float(-0.035f, 0.035f),
                    m_random.Float(0.2f, 0.34f),
                    m_random.Float(-0.035f, 0.035f)
                );
                particle.Duration = m_random.Float(3.2f, 4.6f);
                particle.Time = 0f;
                particle.Size = new Vector2(m_random.Float(0.07f, 0.11f));
                particle.Color = new Color(235, 235, 235, 145);
                particle.BillboardingMode = ParticleBillboardingMode.Camera;
                particle.UseAdditiveBlending = false;
                particle.FlipX = m_random.Bool();
                particle.FlipY = m_random.Bool();
            }
        }

        public override bool Simulate(float dt) {
            m_time += dt;
            int active = 0;
            foreach (FDWhiteSmokeParticle particle in Particles) {
                if (!particle.IsActive) {
                    continue;
                }
                particle.Time += dt;
                if (particle.Time >= particle.Duration) {
                    particle.IsActive = false;
                    continue;
                }
                active++;
                particle.Position += particle.Velocity * dt;
                particle.Velocity *= MathF.Pow(0.55f, dt);
                particle.Velocity.Y += 0.05f * dt;
                float t = particle.Time / particle.Duration;
                float size = MathUtils.Lerp(0.1f, 0.46f, t);
                particle.Size = new Vector2(size);
                particle.Color = new Color(235, 235, 235, (int)(145f * (1f - t)));
                particle.TextureSlot = Math.Min(8, (int)(t * 9f));
            }
            return m_time > 6f && active == 0;
        }
    }
}

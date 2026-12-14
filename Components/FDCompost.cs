using Engine;
using GameEntitySystem;
using TemplatesDatabase;

namespace Game {
    /// <summary>
    /// Organic compost slowly matures into rich soil after three in-game days.
    /// The timer is stored on the block entity so it survives world reloads.
    /// </summary>
    public class ComponentFDCompost : Component, IUpdateable {
        ComponentBlockEntity m_blockEntity;
        SubsystemTerrain m_subsystemTerrain;
        SubsystemGameInfo m_subsystemGameInfo;
        SubsystemTimeOfDay m_subsystemTimeOfDay;
        float m_startTime = -1f;

        public UpdateOrder UpdateOrder => UpdateOrder.Default;

        public override void Load(ValuesDictionary valuesDictionary, IdToEntityMap idToEntityMap) {
            base.Load(valuesDictionary, idToEntityMap);
            m_blockEntity = Entity.FindComponent<ComponentBlockEntity>(true);
            m_subsystemTerrain = Project.FindSubsystem<SubsystemTerrain>(true);
            m_subsystemGameInfo = Project.FindSubsystem<SubsystemGameInfo>(true);
            m_subsystemTimeOfDay = Project.FindSubsystem<SubsystemTimeOfDay>(true);
            m_startTime = valuesDictionary.GetValue("StartTime", -1f);
        }

        public override void Save(ValuesDictionary valuesDictionary, EntityToIdMap entityToIdMap) {
            base.Save(valuesDictionary, entityToIdMap);
            valuesDictionary.SetValue("StartTime", m_startTime);
        }

        public void Update(float dt) {
            if (m_blockEntity == null || m_subsystemTimeOfDay == null) {
                return;
            }
            double now = m_subsystemGameInfo.TotalElapsedGameTime;
            if (m_startTime < 0f) {
                m_startTime = (float)now;
                return;
            }
            if (now - m_startTime < 3.0 * m_subsystemTimeOfDay.DayDuration) {
                return;
            }
            Point3 p = m_blockEntity.Coordinates;
            int value = m_subsystemTerrain.Terrain.GetCellValue(p.X, p.Y, p.Z);
            if (Terrain.ExtractContents(value) != BlocksManager.GetBlockIndex<FDOrganicCompostBlock>()) {
                return;
            }
            m_subsystemTerrain.ChangeCell(
                p.X,
                p.Y,
                p.Z,
                Terrain.MakeBlockValue(BlocksManager.GetBlockIndex<FDRichSoilBlock>())
            );
        }
    }
}

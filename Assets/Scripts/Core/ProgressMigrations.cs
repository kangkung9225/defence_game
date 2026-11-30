using System;

namespace DefenceGame.Core
{
    /// <summary>
    /// 진행 데이터 스키마 마이그레이션. 버전이 올라갈 때 여기에 단계를 추가한다.
    /// 저장 파일을 읽은 뒤 반드시 한 번 통과시킨다.
    /// </summary>
    public static class ProgressMigrations
    {
        /// <summary>마이그레이션이 실제로 필요했으면 true.</summary>
        public static bool Migrate(ProgressData data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            if (data.SchemaVersion <= 0)
            {
                data.SchemaVersion = 1;
            }

            bool changed = false;
            while (data.SchemaVersion < ProgressData.CurrentSchemaVersion)
            {
                switch (data.SchemaVersion)
                {
                    case 1:
                        // v1 -> v2: 포인트·해금·덱·업그레이드·별점·통계·플래그 필드는
                        // 기본값으로 이미 존재하므로 별도 변환이 없다.
                        data.SchemaVersion = 2;
                        break;

                    default:
                        data.SchemaVersion = ProgressData.CurrentSchemaVersion;
                        break;
                }

                changed = true;
            }

            return changed;
        }
    }
}

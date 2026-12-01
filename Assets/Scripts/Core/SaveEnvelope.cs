using System;

namespace DefenceGame.Core
{
    /// <summary>
    /// 저장 단위의 봉투. 게임 데이터(payload)와 동기화용 메타데이터를 함께 담는다.
    /// 로컬 파일과 클라우드(Google / 크레타스)가 같은 형식을 쓴다.
    /// payload는 직렬화된 진행 데이터이며 Core는 내용을 해석하지 않는다.
    /// </summary>
    public readonly struct SaveEnvelope
    {
        public const int CurrentEnvelopeVersion = 1;

        public SaveEnvelope(
            string payload,
            int schemaVersion,
            long revision,
            long updatedAtUnixSeconds,
            string deviceId,
            int envelopeVersion = CurrentEnvelopeVersion)
        {
            if (payload == null)
            {
                throw new ArgumentNullException(nameof(payload));
            }

            if (envelopeVersion <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(envelopeVersion));
            }

            if (schemaVersion <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(schemaVersion));
            }

            if (revision < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(revision));
            }

            if (updatedAtUnixSeconds < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(updatedAtUnixSeconds));
            }

            EnvelopeVersion = envelopeVersion;
            SchemaVersion = schemaVersion;
            Revision = revision;
            UpdatedAtUnixSeconds = updatedAtUnixSeconds;
            DeviceId = deviceId ?? string.Empty;
            Payload = payload;
        }

        public int EnvelopeVersion { get; }

        /// <summary>진행 데이터 스키마 버전(ProgressData.CurrentSchemaVersion).</summary>
        public int SchemaVersion { get; }

        /// <summary>저장할 때마다 1씩 증가한다. 클라우드 충돌 판정 기준.</summary>
        public long Revision { get; }

        public long UpdatedAtUnixSeconds { get; }

        public string DeviceId { get; }

        /// <summary>직렬화된 진행 데이터. Core는 해석하지 않는다.</summary>
        public string Payload { get; }

        /// <summary>봉투가 없는 상태(클라우드에 저장본이 없음).</summary>
        public bool IsEmpty => EnvelopeVersion == 0;

        public bool IsNewerThan(SaveEnvelope other)
        {
            if (other.IsEmpty)
            {
                return !IsEmpty;
            }

            if (Revision != other.Revision)
            {
                return Revision > other.Revision;
            }

            return UpdatedAtUnixSeconds > other.UpdatedAtUnixSeconds;
        }

        /// <summary>같은 데이터에 새 revision을 매긴 봉투를 만든다.</summary>
        public SaveEnvelope Next(string payload, long updatedAtUnixSeconds, string deviceId)
        {
            return new SaveEnvelope(
                payload,
                SchemaVersion,
                Revision + 1,
                updatedAtUnixSeconds,
                deviceId,
                EnvelopeVersion);
        }
    }
}

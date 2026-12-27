// rev 2026-12-27

namespace Ans.Net10.Common
{

    /// <summary>
    /// Хелпер периодического интервального таймера для отслеживания моментов наступления событий.
    /// </summary>
    public class TinyTimerHelper
    {

        private readonly TimeProvider _timeProvider;


        /* ctor */


        /// <summary>
        /// Инициализирует новый экземпляр класса <see cref="TinyTimerHelper"/> и вычисляет метку первого стопа.
        /// </summary>
        /// <param name="span">Интервал времени между событиями (должен быть строго больше <see cref="TimeSpan.Zero"/>).</param>
        /// <param name="useEqualIntervals">
        /// Если <see langword="true"/>, шаг следующего стопа строго прибавляется
        /// к предыдущему плановому времени (сетка). 
        /// Если <see langword="false"/>, следующий шаг рассчитывается
        /// от фактического момента вызова метода проверки.
        /// </param>
        /// <param name="timeProvider">
        /// Провайдер времени для получения текущего UTC-времени. Если не указан, используется <see cref="TimeProvider.System"/>.
        /// </param>
        public TinyTimerHelper(
            TimeSpan span,
            bool useEqualIntervals,
            TimeProvider? timeProvider = null)
        {
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(span, TimeSpan.Zero);
            _timeProvider = timeProvider ?? TimeProvider.System;
            Span = span;
            UseEqualIntervals = useEqualIntervals;
            NextStop = _timeProvider.GetUtcNow() + Span;
        }


        /* properties */


        /// <summary>
        /// Возвращает или задает интервал времени между событиями.
        /// </summary>
        /// <value>
        /// Значение <see cref="TimeSpan"/>, определяющее периодичность срабатывания таймера.
        /// </value>
        public TimeSpan Span { get; set; }


        /// <summary>
        /// Возвращает или задает временную метку (UTC) следующего запланированного срабатывания таймера.
        /// </summary>
        /// <value>
        /// Значение <see cref="DateTimeOffset"/>, представляющее собой время ближайшего целевого стопа.
        /// </value>
        public DateTimeOffset NextStop { get; set; }


        /// <summary>
        /// Возвращает или задает признак использования строгой фиксированной сетки интервалов.
        /// </summary>
        /// <value>
        /// Значение <see langword="true"/>, если используется фиксированная временная сетка, независящая от задержек вызова; 
        /// и <see langword="false"/>, если каждый новый интервал отсчитывается от момента фактической фиксации события.
        /// </value>
        public bool UseEqualIntervals { get; set; }


        /* functions */


        /// <summary>
        /// Проверяет, наступило ли запланированное время. Если время пришло,
        /// автоматически сдвигает метку следующего стопа.
        /// </summary>
        /// <remarks>
        /// Если текущее время превысило или сравнялось с меткой <see cref="NextStop"/>, метод фиксирует 
        /// срабатывание таймера и производит сдвиг <see cref="NextStop"/> вперед на интервал <see cref="Span"/> 
        /// в соответствии с выбранным режимом <see cref="UseEqualIntervals"/>.
        /// </remarks>
        /// <returns>
        /// Значение <see langword="true"/>, если интервал времени пройден и событие наступило; 
        /// в противном случае — <see langword="false"/>.
        /// </returns>
        public bool Test()
        {
            var now1 = _timeProvider.GetUtcNow();
            if (NextStop > now1)
                return false;
            NextStop = UseEqualIntervals
                ? NextStop + Span
                : now1 + Span;
            return true;
        }

    }

}

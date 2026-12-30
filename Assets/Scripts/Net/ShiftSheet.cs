using System;
using Gazon.Core;

namespace Gazon.Net
{
    /// <summary>Всё, что нужно гостю, чтобы увидеть те же карточки, камеры, итоги, вечер и магазин, что и хост. Уходит, когда изменилось.</summary>
    [Serializable]
    public class ShiftSheet
    {
        public SaveData save;
        public string card = "";       // чья карточка открыта: событие смены, находка или ночь
        public int garagePrice;
        public bool dealDone;
        public string garageQuote = "";
        public CameraFrameData[] frames = Array.Empty<CameraFrameData>(); // без пометки, где улика
        public int[] crossed = Array.Empty<int>();
        public int served, angry, returns, stolen;
        public float earned, fines;
        public string firedFor = "";
    }
}

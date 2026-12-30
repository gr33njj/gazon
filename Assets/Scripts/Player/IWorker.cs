using Gazon.Core;
using Gazon.World;

namespace Gazon.Player
{
    /// <summary>
    /// Чьими руками что-то делается: игрок за этим компьютером (PlayerInteraction) или напарник (Colleague у хоста).
    /// Мир обращается к рукам только так, поэтому ему всё равно, кто принёс коробку.
    /// </summary>
    public interface IWorker
    {
        Box CarriedBox { get; }
        CharacterData Character { get; }
        void PickUpBox(Box box);
        void DropCarriedBox(bool destroyBox = false);
        /// <summary>Сообщение лично ему.</summary>
        void Tell(string message, string kind = "");
        void GrantSpeedBuff(float seconds);
        void GrantDopamine(float seconds);
        /// <summary>Выдача с нажатием клавиши: результат придёт в WindowStation.FinishQte.</summary>
        void StartQte(WindowStation window);
    }
}

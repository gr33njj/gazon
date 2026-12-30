using Gazon.Core;
using Gazon.Customers;
using Gazon.Player;
using Gazon.World;

namespace Gazon.Net
{
    /// <summary>
    /// Поручения гостя: сам он мир не меняет, а просит хоста сделать это его руками. Не вышло (коробку уже взяли, клиент ушёл) —
    /// хост просто ничего не делает, и у гостя всё остаётся как было.
    /// </summary>
    public static class Errand
    {
        public enum Verb : byte { Take, Shelve, Return, Serve, Qte, Babka, Eye, Wipe, Courier, Pet, Steal, Signal, Mishap, Dent, ScanBox, ScanHuman, Note }

        public static void Ask(Verb verb, int id = 0, int detail = 0) => Coop.SendErrand(verb, id, detail);

        /// <summary>Хост исполняет. Гость мог и ошибиться, и отстать, поэтому каждое действие проверяет само себя.</summary>
        public static void Do(Colleague who, Verb verb, int id, int detail)
        {
            var gm = GameManager.Instance;
            if (who == null || gm.State != GameState.Play) return;
            switch (verb)
            {
                case Verb.Take: Box.Find(id)?.Take(who); break;
                case Verb.Shelve: ShelfCell.Shelve(who); break;
                case Verb.Return: ReturnsTable.Process(who); break;
                case Verb.Serve: WindowStation.ByNumber(id)?.Serve(who); break;
                case Verb.Qte:
                    var window = WindowStation.ByNumber(id);
                    if (window != null && who.QteWindow == window) window.FinishQte(who, detail == 1);
                    who.QteWindow = null;
                    break;
                case Verb.Babka: Customer.Find(id)?.HearGuess(who, detail == 1); break;
                case Verb.Eye: Customer.Find(id)?.HearProfile(who, detail == 1); break;
                case Verb.Wipe: Puddle.Find(id)?.Wipe(who); break;
                case Verb.Courier: CourierSpawner.Instance.Settle(who); break;
                case Verb.Pet:
                    if (Cat.InRoom) Cat.Pet(who);
                    break;
                case Verb.Steal: Box.Find(id)?.Steal(who); break;
                case Verb.Signal:
                    var signal = (ShiftSignal)id;
                    // Остальное хост видит сам.
                    if (signal == ShiftSignal.Smiled || signal == ShiftSignal.ToiletUsed || signal == ShiftSignal.SmokeBreak
                        || signal == ShiftSignal.Lifted || signal == ShiftSignal.LiftFailed || signal == ShiftSignal.Spoke) gm.Events.Signal(signal);
                    break;
                case Verb.Mishap: gm.PayForMishap((Mishap)id, who.Id); break;
                case Verb.Dent: who.CarriedBox?.Dent(); break;
                case Verb.ScanBox: MondeoScanner.ScanBox(Box.Find(id), who); break;
                case Verb.ScanHuman:
                    var customer = Customer.Find(id);
                    if (id == 0 || customer != null) MondeoScanner.ScanHuman(customer, who, detail); // 0 — курьер
                    break;
                case Verb.Note: SashaNote.Read(); break;
            }
        }
    }
}

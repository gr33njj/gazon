using System;
using System.Collections.Generic;
using System.IO;
using Gazon.Core;
using Gazon.Customers;
using Gazon.World;
using UnityEngine;

namespace Gazon.Net
{
    /// <summary>
    /// Зал хоста у гостей: коробки, клиенты, лужи. Каждый предмет описывает себя сам (Store) и сам же себя по описанию
    /// восстанавливает (Follow). Уходит только то, что изменилось с прошлого раза.
    /// </summary>
    public static class WorldSync
    {
        private enum Thing : byte { Box, Customer, Steps, Puddle, Hall, Clock }

        private const float Every = 0.08f;

        private static readonly Dictionary<(Thing, int), byte[]> Sent = new Dictionary<(Thing, int), byte[]>();
        private static readonly HashSet<(Thing, int)> Seen = new HashSet<(Thing, int)>();
        private static readonly List<(Thing, int)> Gone = new List<(Thing, int)>();
        private static readonly MemoryStream Buffer = new MemoryStream();
        private static readonly BinaryWriter Writer = new BinaryWriter(Buffer);
        private static readonly byte[] Nothing = new byte[0];
        private static float timer;

        /// <summary>Гость: по этим часам идут клиенты.</summary>
        public static RemoteClock Clock { get; } = new RemoteClock();
        /// <summary>Гость: когда у хоста было то, что приходит сейчас.</summary>
        public static float HeardTime { get; private set; }

        /// <summary>Началась смена: у гостей зал уже пуст.</summary>
        public static void Reset()
        {
            Sent.Clear();
            timer = 0f;
        }

        /// <summary>Пришёл новый человек: рассказать всё ещё раз. Что исчезнет — помним: у остальных оно пока есть.</summary>
        public static void Repeat()
        {
            foreach (var key in new List<(Thing, int)>(Sent.Keys)) Sent[key] = Nothing;
        }

        // ---------- Хост ----------

        public static void Tick(float dt)
        {
            timer -= dt;
            if (timer > 0f) return;
            timer = Mathf.Max(0f, timer + Every); // остаток не теряем: пакеты уходят ровнее

            Seen.Clear();
            Tell(Thing.Clock, 0, StoreClock); // первым: остальное — на это время
            // Порядок важен: клиент ссылается на свою коробку.
            foreach (var box in Box.All)
                if (box.Id != 0 && box.State != BoxState.HandedOver) Tell(Thing.Box, box.Id, box.Store);
            foreach (var customer in Customer.Active)
            {
                if (customer.Id == 0) continue;
                Tell(Thing.Customer, customer.Id, customer.Store);
                Tell(Thing.Steps, customer.Id, customer.StoreSteps);
            }
            foreach (var puddle in Puddle.Everywhere)
                if (puddle.Id != 0) Tell(Thing.Puddle, puddle.Id, puddle.Store);
            Tell(Thing.Hall, 0, StoreHall); // после коробок: на одной из них кот

            Gone.Clear();
            foreach (var key in Sent.Keys)
                if (!Seen.Contains(key)) Gone.Add(key);
            foreach (var key in Gone)
            {
                Sent.Remove(key);
                if (key.Item1 != Thing.Steps) Coop.SendThing((byte)key.Item1, key.Item2, null);
            }
        }

        private static void StoreClock(BinaryWriter writer) => writer.Write(Time.time);

        /// <summary>Чего в зале по одному: курьер, урна, записка, кот — и что сейчас идёт.</summary>
        private static void StoreHall(BinaryWriter writer)
        {
            writer.Write(CourierSpawner.Instance.Current != null);
            writer.Write(ShelfCell.UrnKey);
            writer.Write(SashaNote.Exists);
            writer.Write(SashaNote.Position.x);
            writer.Write(SashaNote.Position.y);
            writer.Write(SashaNote.Position.z);
            writer.Write(Cat.InRoom);
            writer.Write(Cat.BoxId);
            writer.Write(Cat.Petted);
            GameManager.Instance.Events.StoreProgress(writer);
        }

        private static void FollowHall(BinaryReader reader)
        {
            CourierSpawner.Instance.Follow(reader.ReadBoolean());
            ShelfCell.FollowUrn(reader.ReadString());
            bool note = reader.ReadBoolean();
            SashaNote.Follow(note, new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle()));
            bool cat = reader.ReadBoolean();
            int under = reader.ReadInt32();
            Cat.Follow(cat, under, reader.ReadBoolean());
            GameManager.Instance.Events.FollowProgress(reader);
        }

        private static void Tell(Thing thing, int id, Action<BinaryWriter> store)
        {
            Seen.Add((thing, id));
            Buffer.SetLength(0);
            store(Writer);
            var bytes = Buffer.GetBuffer();
            int length = (int)Buffer.Length;
            if (Sent.TryGetValue((thing, id), out var old) && Same(old, bytes, length)) return;
            Sent[(thing, id)] = old = Buffer.ToArray();
            Coop.SendThing((byte)thing, id, old);
        }

        private static bool Same(byte[] old, byte[] now, int length)
        {
            if (old.Length != length) return false;
            for (int i = 0; i < length; i++)
                if (old[i] != now[i]) return false;
            return true;
        }

        // ---------- Гость ----------

        public static void Hear(byte kind, int id, bool exists, BinaryReader reader)
        {
            switch ((Thing)kind)
            {
                case Thing.Box:
                    var box = Box.Find(id);
                    if (!exists)
                    {
                        if (box != null) box.Vanish();
                        return;
                    }
                    if (box == null) box = ReturnSpawner.Instance.CreateBox(Vector3.zero);
                    box.Follow(id, reader);
                    break;
                case Thing.Customer:
                    var customer = Customer.Find(id);
                    if (!exists)
                    {
                        if (customer != null) customer.Dissolve();
                        return;
                    }
                    int model = reader.ReadByte();
                    if (customer == null) customer = CustomerSpawner.Instance.Create(model);
                    customer.Follow(id, reader);
                    break;
                case Thing.Steps:
                    var walker = Customer.Find(id);
                    if (walker != null) walker.FollowSteps(reader);
                    break;
                case Thing.Puddle:
                    var puddle = Puddle.Find(id);
                    if (!exists)
                    {
                        if (puddle != null) puddle.Dry();
                    }
                    else if (puddle == null) Puddle.Follow(id, reader);
                    break;
                case Thing.Clock:
                    float time = reader.ReadSingle();
                    if (float.IsNaN(time) || float.IsInfinity(time)) throw new FormatException("не время");
                    HeardTime = time;
                    Clock.Hear(time);
                    break;
                case Thing.Hall:
                    FollowHall(reader);
                    break;
                default:
                    throw new FormatException("неизвестный предмет");
            }
        }
    }
}

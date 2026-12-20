using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Json;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace EscapeFromSahur.Editor
{
    public sealed class LayoutSource
    {
        public Dictionary<string, RoomSource> rooms;
        public string[] edges, hides;
        public Dictionary<string, string[]> spawns;
        public Dictionary<string, string> sites;
    }

    public sealed class RoomSource
    {
        public string name;
        public float[] center;
    }

    internal static class ContentImport
    {
        const string Path = "Assets/EscapeFromSahur/Content/Generated/Manor.asset";
        static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);

        static string Read(string file) => Utf8.GetString(File.ReadAllBytes("EscapeFromSahur/data/" + file)).TrimStart('\uFEFF');

        static T Json<T>(string file)
        {
            var options = new DataContractJsonSerializerSettings { UseSimpleDictionaryFormat = true };
            using var stream = new MemoryStream(Utf8.GetBytes(Read(file)));
            return (T)new DataContractJsonSerializer(typeof(T), options).ReadObject(stream);
        }

        // All three v1 tables use unquoted, single-line fields.
        static TableRow[] Rows(string file, string header, params int[] numbers)
        {
            using var reader = new StringReader(Read(file));
            if (reader.ReadLine() != header) throw new InvalidDataException(file + " — неверный заголовок");
            var rows = new List<TableRow>();
            var keys = new HashSet<string>();
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                var fields = line.Split(',');
                var key = fields[0];
                if (fields.Length != 5 || fields.Take(4).Any(string.IsNullOrWhiteSpace))
                    throw new InvalidDataException(file + " — строка " + (rows.Count + 2));
                if (file == "clips.csv") key += "." + fields[1];
                if (!keys.Add(key)) throw new InvalidDataException(file + " — повтор " + key);
                foreach (var column in numbers)
                    foreach (var part in fields[column].Split('+'))
                        if (!(file == "clips.csv" && column == 4 && fields[4] == "") &&
                            !decimal.TryParse(part, NumberStyles.Float, CultureInfo.InvariantCulture, out _))
                            throw new InvalidDataException(file + " — число " + key);
                rows.Add(new TableRow { key = key, fields = fields });
            }
            if (rows.Count == 0) throw new InvalidDataException(file);
            return rows.ToArray();
        }

        static Catalog Load()
        {
            var map = Json<LayoutSource>("layout.json");
            var catalog = new Catalog {
                rooms = map.rooms.OrderBy(x => x.Key).Select(x => new Room {
                    id = x.Key, name = x.Value.name, center = x.Value.center
                }).ToArray(),
                edges = map.edges, hides = map.hides,
                spawns = map.spawns.OrderBy(x => x.Key).Select(x =>
                    new Placement { id = x.Key, rooms = x.Value }).ToArray(),
                sites = map.sites.OrderBy(x => x.Key).Select(x =>
                    new Placement { id = x.Key, rooms = new[] { x.Value } }).ToArray(),
                modes = Json<Mode[]>("modes.json"),
                achievements = Rows("achievements.csv", "id,ru,predicate_ru,shards,hidden", 3, 4),
                clips = Rows("clips.csv", "actor,clip,seconds,loop,markersSec", 2, 3, 4),
                cues = Rows("cues.csv", "event,variants,maxDistanceM,loop,trimDb", 1, 2, 3, 4)
            };
            foreach (var room in catalog.rooms)
                if (room.center?.Length != 3 || string.IsNullOrWhiteSpace(room.name))
                    throw new InvalidDataException("layout.json — " + room.id);
            foreach (var edge in map.edges)
                if (edge.Split(':').Length != 2 || !edge.Split(':').All(map.rooms.ContainsKey))
                    throw new InvalidDataException("layout.json — " + edge);
            foreach (var id in map.hides.Concat(map.sites.Values).Concat(map.spawns.Values.SelectMany(x => x)))
                if (!map.rooms.ContainsKey(id)) throw new InvalidDataException("layout.json — " + id);
            if (!catalog.modes.Any(x => x.id == "normal"))
                throw new InvalidDataException("modes.json — нет normal");
            return catalog;
        }

        static string Fingerprint(Catalog catalog) => Hash128.Compute(JsonUtility.ToJson(catalog)).ToString();

        [MenuItem("Escape From Sahur/Import Data")]
        static void ImportMenu() => Debug.Log("Импорт данных M0", Import());

        internal static ManorData Import()
        {
            var catalog = Load();
            var hash = Fingerprint(catalog);
            var asset = AssetDatabase.LoadAssetAtPath<ManorData>(Path);
            if (asset == null)
            {
                if (File.Exists(Path)) throw new IOException("Конфликт " + Path);
                Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path));
                AssetDatabase.Refresh();
                asset = ScriptableObject.CreateInstance<ManorData>();
                asset.catalog = catalog;
                asset.importedHash = hash;
                AssetDatabase.CreateAsset(asset, Path);
            }
            else
            {
                if (asset.importedHash != Fingerprint(asset.catalog))
                    throw new IOException("Ручные изменения сохранены. Импорт остановлен — " + Path);
                if (asset.importedHash == hash) return asset;
                Undo.RecordObject(asset, "Escape From Sahur Import");
                asset.catalog = catalog;
                asset.importedHash = hash;
                EditorUtility.SetDirty(asset);
            }
            AssetDatabase.SaveAssetIfDirty(asset);
            return asset;
        }
    }
}

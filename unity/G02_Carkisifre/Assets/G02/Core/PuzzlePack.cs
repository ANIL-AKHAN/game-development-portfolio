namespace G02
{
    // Original short test content, not a calibrated production question bank.
    public static class PuzzlePack
    {
        public static Puzzle[] CreateMatch(int seed)
        {var all=Create();FinalCatalog.Validate(all);var random=new System.Random(seed);for(int i=all.Length-1;i>0;i--){int j=random.Next(i+1);var p=all[i];all[i]=all[j];all[j]=p;}return new[]{all[0],all[1],all[2]};}
        public static Puzzle[] CreateVariedMatch(int seed,string[] recent)
        {
            var all=Create();FinalCatalog.Validate(all);var random=new System.Random(seed);for(int i=all.Length-1;i>0;i--){int j=random.Next(i+1);var p=all[i];all[i]=all[j];all[j]=p;}
            var chosen=new System.Collections.Generic.List<Puzzle>();var categories=new System.Collections.Generic.HashSet<string>();var excluded=new System.Collections.Generic.HashSet<string>(recent??new string[0]);
            // Prefer unseen content and distinct categories; relax history only when necessary.
            for(int pass=0;pass<3&&chosen.Count<3;pass++)foreach(var p in all){if(chosen.Count==3)break;if(chosen.Contains(p)||pass==0&&excluded.Contains(p.Id)||pass<2&&categories.Contains(p.Category))continue;chosen.Add(p);categories.Add(p.Category);}
            return chosen.ToArray();
        }
        public static string DifficultyHint(Puzzle puzzle){int letters=0;foreach(char c in puzzle.Answer)if(Turkish.IsLetter(c))letters++;return letters<=14?"Kısa":letters<=21?"Orta":"Uzun";}
        public static Puzzle[] Create()
        {
            return new[] {
                new Puzzle("g02-001", "Günlük yaşam", "Bir fincan kahve"),
                new Puzzle("g02-002", "Doğa", "Yağmurdan sonra gökkuşağı"),
                new Puzzle("g02-003", "Mutfak", "Fırından yeni çıkmış ekmek"),
                new Puzzle("g02-004", "Ev", "Pencere kenarında bir koltuk"),
                new Puzzle("g02-005", "Şehir", "Sokağın köşesindeki kitapçı"),
                new Puzzle("g02-006", "Ev", "Masanın üzerindeki anahtar"),
                new Puzzle("g02-007","Doğa","Gökyüzünde beyaz bulutlar"),new Puzzle("g02-008","Günlük yaşam","Sabah erken saatler"),
                new Puzzle("g02-009","Mutfak","Sıcak çorba kokusu"),new Puzzle("g02-010","Şehir","Taş sokaklar"),
                new Puzzle("g02-011","Yolculuk","Tren penceresinden manzara"),new Puzzle("g02-012","Ev","Renkli perdeler"),
                new Puzzle("g02-013","Doğa","Göl kenarında sessizlik"),new Puzzle("g02-014","Günlük yaşam","Küçük bir hatıra"),
                new Puzzle("g02-015","Mutfak","Taze meyve sepeti"),new Puzzle("g02-016","Şehir","Mahalle bakkalı"),
                new Puzzle("g02-017","Yolculuk","Deniz kenarında bir bank"),new Puzzle("g02-018","Ev","Kitap dolu raflar"),
                new Puzzle("g02-019","Günlük yaşam","Renkli bir uçurtma"),new Puzzle("g02-020","Günlük yaşam","Akşam üstü yürüyüşü"),
                new Puzzle("g02-021","Günlük yaşam","Bir tutam mutluluk"),new Puzzle("g02-022","Şehir","Sabah vapuru"),
                new Puzzle("g02-023","Yolculuk","Uzun bir yol hikayesi"),new Puzzle("g02-024","Ev","Pencereye vuran güneş"),
                new Puzzle("g02-025","Doğa","Çam ağaçlarının gölgesi"),new Puzzle("g02-026","Günlük yaşam","Yağmurlu bir gün"),
                new Puzzle("g02-027","Mutfak","Limonlu ev kurabiyesi"),new Puzzle("g02-028","Şehir","Sahil boyunca bisiklet"),
                new Puzzle("g02-029","Yolculuk","Yeni bir şehir keşfi"),new Puzzle("g02-030","Ev","Duvara asılı tablo")
            };
        }
    }
}

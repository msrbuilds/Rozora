using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

partial class Clock {
    // Arabic readings in plain spelling with brief English and Urdu meanings.
    // References link to the full verse or narration. Some hadith are excerpts.
    static readonly string[][] verses={
        new[]{"112:1","قُلْ هُوَ اللَّهُ أَحَدٌ","Say, He is Allah, the One.","کہہ دیجیے کہ اللہ ایک ہے۔"},
        new[]{"94:5","فَإِنَّ مَعَ الْعُسْرِ يُسْرًا","For with hardship there is ease.","پس یقیناً مشکل کے ساتھ آسانی ہے۔"},
        new[]{"112:2","اللَّهُ الصَّمَدُ","Allah is the One all depend on.","اللہ بے نیاز ہے، سب اس کے محتاج ہیں۔"},
        new[]{"94:7","فَإِذَا فَرَغْتَ فَانْصَبْ","When you are free, devote yourself to worship.","پھر جب فارغ ہوں تو عبادت میں محنت کیجیے۔"},
        new[]{"112:3","لَمْ يَلِدْ وَلَمْ يُولَدْ","He neither begets nor was born.","نہ اس کی کوئی اولاد ہے اور نہ وہ کسی کی اولاد ہے۔"},
        new[]{"94:8","وَإِلَىٰ رَبِّكَ فَارْغَبْ","Turn your longing to your Lord alone.","اور اپنے رب ہی کی طرف رغبت کیجیے۔"},
        new[]{"112:4","وَلَمْ يَكُنْ لَهُ كُفُوًا أَحَدٌ","No one is equal to Him.","اور کوئی اس کے برابر نہیں۔"},
        new[]{"94:6","إِنَّ مَعَ الْعُسْرِ يُسْرًا","Indeed, ease accompanies hardship.","بے شک مشکل کے ساتھ آسانی ہے۔"}
    };
    static readonly string[][] sayings={
        new[]{"1","إِنَّمَا الأَعْمَالُ بِالنِّيَّاتِ","Deeds are judged by intentions.","اعمال کا دار و مدار نیتوں پر ہے۔"},
        new[]{"5027","خَيْرُكُمْ مَنْ تَعَلَّمَ الْقُرْآنَ وَعَلَّمَهُ","The best of you learn and teach the Quran.","تم میں بہترین وہ ہے جو قرآن سیکھے اور سکھائے۔"},
        new[]{"6021","كُلُّ مَعْرُوفٍ صَدَقَةٌ","Every act of kindness is charity.","ہر نیکی صدقہ ہے۔"},
        new[]{"6024","إِنَّ اللَّهَ يُحِبُّ الرِّفْقَ فِي الأَمْرِ كُلِّهِ","Allah loves gentleness in every matter.","اللہ ہر معاملے میں نرمی کو پسند فرماتا ہے۔"},
        new[]{"10","الْمُسْلِمُ مَنْ سَلِمَ الْمُسْلِمُونَ مِنْ لِسَانِهِ وَيَدِهِ","A Muslim keeps fellow Muslims safe from harm by tongue and hand.","مسلمان وہ ہے جس کی زبان اور ہاتھ سے مسلمان محفوظ رہیں۔"},
        new[]{"13","لَا يُؤْمِنُ أَحَدُكُمْ حَتَّى يُحِبَّ لِأَخِيهِ مَا يُحِبُّ لِنَفْسِهِ","Faith calls you to wish for your brother what you wish for yourself.","تم میں سے کوئی مومن نہیں ہوتا جب تک اپنے بھائی کے لیے وہی پسند نہ کرے جو اپنے لیے پسند کرتا ہے۔"},
        new[]{"6018","فَلْيَقُلْ خَيْرًا أَوْ لِيَصْمُتْ","Speak what is good or remain silent.","بھلی بات کہو یا خاموش رہو۔"}
    };
    // The portable update helper runs without constructing a WPF Application.
    static class ReadingFaces {
        internal static readonly FontFamily Arabic=new FontFamily(new Uri("pack://application:,,,/"),"./fonts/#Amiri");
        internal static readonly FontFamily Urdu=new FontFamily(new Uri("pack://application:,,,/"),"./fonts/#Noto Nastaliq Urdu");
    }
    static FontFamily scriptFont {get{return ReadingFaces.Arabic;}}
    static FontFamily nastaliq {get{return ReadingFaces.Urdu;}}
    FontFamily ReadingFont(string value){
        return Faith.language==2 && Array.IndexOf(dhikr,value)<0?nastaliq:scriptFont;
    }
    TextBlock Script(string value,int size,bool rtl){
        return new TextBlock{Text=value,FontFamily=rtl?ReadingFont(value):new FontFamily("Segoe UI"),FontSize=size,TextWrapping=TextWrapping.Wrap,
            FlowDirection=rtl?FlowDirection.RightToLeft:FlowDirection.LeftToRight,TextAlignment=TextAlignment.Center,
            Foreground=Paint("#132F48"),Margin=new Thickness(6,10,6,10)};
    }
    string ReadingRef(Card c,string id){
        return (c==Card.Quran?Tr("Quran","القرآن","قرآن"):Tr("Sahih al-Bukhari","صحيح البخاري","صحیح بخاری"))+" "+id;
    }
    DateTime readingDate;
    void DailyReading(Card c){
        if(readingDate!=Now.Date){
            readingDate=Now.Date;
            pagesOf.Remove(Card.Quran);
            pagesOf.Remove(Card.Hadith);
        }
        bool verse=c==Card.Quran;
        var pool=verse?verses:sayings;
        var item=pool[((Now.Date-new DateTime(1900,1,1)).Days+IndexFor(c,pool.Length))%pool.Length];
        string reference=ReadingRef(c,item[0]);
        FaithRows(item[1],Faith.language==1?reference:Faith.language==2?item[3]:item[2],
            Faith.language==1?"عرض المعاني":reference);
        Controls("Next",(Action)(()=>Advance(c,pool.Length)),"View",(Action)(()=>{
            StackPanel panel;var window=FaithWindow(c,out panel);
            panel.Children.Add(Script(reference,18,Faith.language!=0));
            var original=Script(item[1],31,true);original.FontFamily=scriptFont;panel.Children.Add(original);
            panel.Children.Add(Script(item[2],19,false));
            var urdu=Script(item[3],20,true);urdu.FontFamily=nastaliq;panel.Children.Add(urdu);
            panel.Children.Add(Note(Tr(verse?"English and Urdu give brief meanings.":"Selected wording from the narration with brief meanings. Open the source for the full context.","المعاني مختصرة. افتح المصدر للاطلاع على النص الكامل.","مفہوم مختصر ہے۔ مکمل متن کے لیے ماخذ کھولیں۔")));
            ToolActions(panel,Tr("Open source","فتح المصدر","ماخذ کھولیں"),(Action)(()=>Launch(verse?"https://quran.com/"+item[0].Replace(':','/'):"https://sunnah.com/bukhari:"+item[0])),
                Tr("Today","اليوم","آج"),(Action)(()=>{pagesOf[c]=0;window.Close();UpdateCard(c);}));
            window.ShowDialog();
        }));
    }
}

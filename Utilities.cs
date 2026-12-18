using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

partial class Clock {
    // Only arithmetic tokens are accepted. Percent is a postfix division by 100.
    sealed class Arithmetic {
        string text;int pos;
        char Next {
            get{while(pos<text.Length && Char.IsWhiteSpace(text[pos]))pos++;return pos<text.Length?text[pos]:'\0';}
        }
        bool Take(char ch){if(Next!=ch)return false;pos++;return true;}
        decimal Factor(){
            decimal v;
            if(Take('-'))return -Factor();
            if(Take('+'))return Factor();
            if(Take('(')){
                v=Sum();if(!Take(')'))throw new FormatException();
            }else{
                int from=pos;
                while(pos<text.Length && (Char.IsDigit(text[pos])||text[pos]=='.'))pos++;
                v=Decimal.Parse(text.Substring(from,pos-from),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture);
            }
            if(Take('%'))v/=100;
            return v;
        }
        decimal Product(){
            decimal v=Factor();
            while(true){
                if(Take('*'))v*=Factor();
                else if(Take('/'))v/=Factor();
                else return v;
            }
        }
        decimal Sum(){
            decimal v=Product();
            while(true){
                if(Take('+'))v+=Product();
                else if(Take('-'))v-=Product();
                else return v;
            }
        }
        public static decimal Calculate(string input){
            if(String.IsNullOrWhiteSpace(input)||input.Length>160)throw new FormatException();
            var p=new Arithmetic{text=input.Replace('×','*').Replace('÷','/').Replace('−','-')};
            decimal value=p.Sum();
            if(p.pos!=p.text.Length)throw new FormatException();
            return value;
        }
    }
    static readonly Dictionary<string,decimal> factors=new Dictionary<string,decimal>{
        {"cm → in",1/2.54m},{"km → mi",1/1.609344m},{"m → ft",1/.3048m},{"kg → lb",1/.45359237m},
        {"L → US gal",1/3.785411784m},{"h → min",60},{"GiB → MiB",1024},{"°C → °F",1.8m}
    };
    static decimal ConvertMeasure(decimal value,string pair,bool reverse){
        decimal offset=pair=="°C → °F"?32:0;
        return reverse?(value-offset)/factors[pair]:value*factors[pair]+offset;
    }
    static TextBox PromptBox(Panel panel,string label){
        var box=new TextBox{Padding=new Thickness(9),FontSize=19,MaxLength=160,Margin=new Thickness(0,10,0,5)};
        AutomationProperties.SetName(box,label);panel.Children.Add(box);return box;
    }
    readonly List<string> sums=new List<string>();
    void CalculatorCard(){
        Line(sums.Count==0?"Ready to calculate":sums[0],0,accent,29);
        Line(sums.Count>1?sums[1]:"Try 240 × 15% or (8 + 4) ÷ 3",1,ink,22);
        Line(sums.Count+" recent results  ·  This session",2,muted,21);
        Controls("Calculate",(Action)(()=>CalculatorDialog(false)),"Convert",(Action)(()=>CalculatorDialog(true)),"Clear",(Action)(()=>{sums.Clear();UpdateCard(Card.Calculator);}));
    }
    void CalculatorDialog(bool convert){
        StackPanel panel;var window=ToolWindow(Card.Calculator,out panel);
        window.Height=630;
        panel.Children.Add(Note("Use a decimal point. 15% means 0.15. Press Enter to calculate."));
        var input=PromptBox(panel,"Expression");
        var units=new ComboBox{ItemsSource=factors.Keys,SelectedIndex=0,Padding=new Thickness(7)};
        AutomationProperties.SetName(units,"Conversion");
        var reverse=new CheckBox{Content="Reverse direction",Margin=new Thickness(0,8,0,8)};
        if(convert){panel.Children.Add(units);panel.Children.Add(reverse);}
        var answer=Note("");answer.FontSize=19;panel.Children.Add(answer);
        var history=new ListBox{Height=104};
        AutomationProperties.SetName(history,"Recent calculations");
        Action refresh=()=>{history.ItemsSource=sums.ToArray();};
        refresh();
        Action equals=()=>{
            try{
                decimal value=Arithmetic.Calculate(input.Text);
                string source=input.Text;
                string suffix="";
                if(convert){
                    string pair=(string)units.SelectedItem;
                    bool back=reverse.IsChecked==true;
                    value=ConvertMeasure(value,pair,back);
                    var labels=pair.Split('→');
                    source+=" "+labels[back?1:0].Trim();suffix=" "+labels[back?0:1].Trim();
                }
                string result=value.ToString("0.###########################",CultureInfo.InvariantCulture);
                answer.Text="= "+result+suffix;
                sums.Insert(0,source+" = "+result+suffix);if(sums.Count>20)sums.RemoveAt(20);
                refresh();UpdateCard(Card.Calculator);
                input.Text=result;input.SelectAll();input.Focus();
            }catch(DivideByZeroException){answer.Text="Cannot divide by zero.";}
            catch(OverflowException){answer.Text="Number outside decimal range.";}
            catch(FormatException){answer.Text="Check the expression and parentheses.";}
        };
        if(!convert){
            var keypad=new System.Windows.Controls.Primitives.UniformGrid{Columns=4};
            foreach(var key in new[]{"7","8","9","÷","4","5","6","×","1","2","3","−","0",".","%","+","(",")","C","="}){
                string k=key;
                var b=PanelButton(k,()=>{
                    if(k=="="){equals();return;}
                    if(k=="C")input.Clear();
                    else if(input.Text.Length-input.SelectionLength<160){
                        int caret=input.SelectionStart;
                        if(input.SelectionLength==input.Text.Length && "+−×÷%".Contains(k)){caret=input.Text.Length;input.Select(caret,0);}
                        input.SelectedText=k;input.CaretIndex=caret+1;
                    }
                    input.Focus();
                });
                b.Margin=new Thickness(2);keypad.Children.Add(b);
            }
            panel.Children.Add(keypad);
        }else ToolActions(panel,"Convert",equals);
        panel.Children.Add(Note("Recent results · kept in memory"));panel.Children.Add(history);
        input.KeyDown+=(s,e)=>{if(e.Key==System.Windows.Input.Key.Enter){e.Handled=true;equals();}};
        window.Loaded+=(s,e)=>input.Focus();window.ShowDialog();
    }


    void SearchCard(){
        Line("Find it on this PC",0,accent,30);
        Line("Start menu  ·  Files and folders",1,ink,24);
        Line("Only Web sends a query to Bing",2,muted,21);
        Controls("Apps",(Action)(()=>SearchDialog(0)),"Files",(Action)(()=>SearchDialog(1)),"Web",(Action)(()=>SearchDialog(2)));
    }
    static string SearchTarget(string query,bool web){
        return (web?"https://www.bing.com/search?q=":"search-ms:query=")+Uri.EscapeDataString(query);
    }
    static string[] AppLinks(){
        var result=new List<string>();
        foreach(var location in new[]{Environment.SpecialFolder.Programs,Environment.SpecialFolder.CommonPrograms}){
            var root=Environment.GetFolderPath(location);
            if(String.IsNullOrEmpty(root))continue;
            var dirs=new Stack<string>();dirs.Push(root);
            while(dirs.Count!=0){
                string dir=dirs.Pop();
                try{
                    foreach(var path in Directory.GetDirectories(dir))
                        if((File.GetAttributes(path)&FileAttributes.ReparsePoint)==0)dirs.Push(path);
                    result.AddRange(Directory.GetFiles(dir,"*.lnk").Where(x=>Path.GetExtension(x).Equals(".lnk",StringComparison.OrdinalIgnoreCase)));
                }catch(IOException){}catch(UnauthorizedAccessException){}
            }
        }
        return result.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x=>Path.GetFileName(x)).ToArray();
    }
    void SearchDialog(int mode){
        StackPanel panel;var window=ToolWindow(Card.Search,out panel);
        string[] descriptions={"Search Start menu shortcuts. Select a result to launch it.",
            "Search files and folders in Windows Explorer.","Open a Bing search in your browser. Only the submitted text is sent."};
        panel.Children.Add(Note(descriptions[mode]));
        var input=PromptBox(panel,"Search terms");
        var status=Note(mode==0?"Loading shortcuts…":"");
        var choices=new ListBox{Height=240};
        AutomationProperties.SetName(choices,"Matching shortcuts");
        string[] links={};
        Action filter=()=>{
            choices.Items.Clear();
            foreach(var file in links.Where(f=>Path.GetFileNameWithoutExtension(f).IndexOf(input.Text.Trim(),StringComparison.OrdinalIgnoreCase)>=0))
                choices.Items.Add(new ListBoxItem{Content=Path.GetFileNameWithoutExtension(file),Tag=file,ToolTip=file,Padding=new Thickness(5)});
            status.Text=choices.Items.Count+" shortcuts";
            if(choices.Items.Count>0)choices.SelectedIndex=0;
        };
        Action open=()=>{
            if(mode==0){
                var item=choices.SelectedItem as ListBoxItem;
                if(item==null)return;
                Launch((string)item.Tag);
            }else{
                if(String.IsNullOrWhiteSpace(input.Text)){status.Text="Enter a search term.";return;}
                Launch(SearchTarget(input.Text.Trim(),mode==2));
            }
            window.Close();
        };
        ToolActions(panel,mode==0?"Launch selected":mode==1?"Search files and folders":"Search Bing",open);
        panel.Children.Add(status);
        if(mode==0){
            panel.Children.Add(choices);
            input.TextChanged+=(s,e)=>filter();
            choices.MouseDoubleClick+=(s,e)=>open();
            window.Loaded+=async(s,e)=>{
                try{links=await Task.Run(()=>AppLinks());filter();}
                catch(Exception){status.Text="Start menu unavailable.";}
            };
        }else window.Height=300;
        window.Loaded+=(s,e)=>input.Focus();
        window.PreviewKeyDown+=(s,e)=>{
            if(e.Key==System.Windows.Input.Key.Enter && (input.IsKeyboardFocused||choices.IsKeyboardFocusWithin)){
                e.Handled=true;open();
            }
        };
        window.ShowDialog();
    }
}

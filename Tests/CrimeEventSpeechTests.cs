using Cottle;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;
using System;
using System.IO;
using System.Linq;

namespace Tests
{
    [TestClass, TestCategory("UnitTests")]
    public class CrimeEventSpeechTests
    {
        private static JObject Personality()
        {
            var folder=new DirectoryInfo(AppContext.BaseDirectory);
            while(folder!=null)
            {
                var path=Path.Combine(folder.FullName,"SpeechResponder","eddi.json");
                if(File.Exists(path)) { return JObject.Parse(File.ReadAllText(path)); }
                folder=folder.Parent;
            }
            throw new FileNotFoundException("Repository default personality not found.");
        }
        private static Value Convert(JToken token)
        {
            if(token is JObject obj) { return obj.Properties().ToDictionary(p=>(Value)p.Name,p=>Convert(p.Value)); }
            if(token is JArray array) { return array.Select(Convert).ToArray(); }
            return token?.Type switch
            {
                JTokenType.String => (Value)token.Value<string>(),JTokenType.Integer or JTokenType.Float => (Value)token.Value<decimal>(),
                JTokenType.Boolean => (Value)token.Value<bool>(),_=>Value.Undefined
            };
        }
        private static string Render(string name,string json)
        {
            var script=Personality()["scripts"][name]["script"].Value<string>();
            var values=((JObject)JObject.Parse(json)).Properties().ToDictionary(p=>(Value)p.Name,p=>Convert(p.Value));
            values["true"]=true;values["false"]=false;
            values["Approximate"]=Value.FromFunction(Function.CreateNative1((r,v,w)=>v.AsString));
            values["List"]=Value.FromFunction(new EddiScriptResolverService.CustomFunctions.List().function);
            values["SetState"]=Value.FromFunction(Function.CreateNative2((r,k,v,w)=>""));
            var parsed=Document.CreateDefault(script,new DocumentConfiguration { Trimmer=DocumentConfiguration.TrimRepeatedWhitespaces,NbCycleMax=100000 });
            Assert.IsTrue(parsed.Success,string.Join(";",parsed.Reports));
            return Utilities.GeneratedRegex.WhiteSpaceRegex().Replace(parsed.DocumentOrThrow.Render(Context.CreateBuiltin(values))," ").Replace(" .",".").Trim();
        }
        [TestMethod]
        public void GroupedConfirmedFinesMatchRequestedWording()
        {
            Assert.AreEqual("Crime reported: Blocking a landing pad. Confirmed fines: 800 credits from Example Faction and 200 credits from Example Power.",
                Render("Crime reported","""
                {"event":{"crime":"Blocking a landing pad","jurisdictions":[{"type":"Faction","name":"Example Faction","fine":800,"confirmed":true,"hostile":true},{"type":"Power","name":"Example Power","fine":200,"confirmed":true,"hostile":false}]}}
                """));
        }
        [TestMethod]
        public void PendingAnnouncementIsOffenceFirstAndDoesNotRepeatHostility()
        {
            var input="""{"event":{"crime":"assault","jurisdictions":[{"name":"Faction","bounty":5000,"confirmed":false,"hostile":true},{"name":"Power","bounty":1200,"confirmed":false,"hostile":false}]}}""";
            Assert.AreEqual("Unconfirmed crime: assault.", Render("Crime reported", input));
        }
        [TestMethod]
        public void ConfirmationGroupsThreeAuthoritiesUsingRealListPunctuation()
        {
            Assert.AreEqual("Bounties confirmed: 4800 credits from Faction, 1200 credits from Power, and 20 credits from Third.",
                Render("Crime confirmed","""{"event":{"jurisdictions":[{"name":"Faction","confirmedbounty":4800},{"name":"Power","confirmedbounty":1200},{"name":"Third","confirmedbounty":20}]}}"""));
        }
        [TestMethod]
        public void MissingConfirmationAmountsDoNotAnnounceZeroOrAdditionalOffences()
        {
            Assert.AreEqual("Crime confirmed with Faction.",Render("Crime confirmed","""{"event":{"jurisdictions":[{"name":"Faction","fine":999,"bounty":888}]}}"""));
        }
        [TestMethod]
        public void PayoffNamesJurisdictionsAndTierWithoutReportingAmounts()
        {
            Assert.AreEqual("Crime payment processed through crime tier 2 for Faction and Localized Power.",
                Render("Crime payoff", """
                    {"event":{"maxtierpaidoff":2,"jurisdictions":[{"name":"Faction","fine":3200},{"name":"Power","localizedname":"Localized Power","bounty":79200}]}}
                    """));
        }
    }
}

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Wasteland2AccessibilityMod.Texts;
using Xunit;

namespace Wasteland2AccessibilityMod.Tests
{
    /// <summary>What is said stands in Texts, where it can be read and translated as a whole.</summary>
    public class SpokenTextTests
    {
        // Each setting is one line there, with its name and its explanation.
        private static readonly string[] OwnTables = { "ModConfig.cs" };

        // What the game and the loader call things; nobody hears it.
        private static readonly string[] Names =
            { "Attack Current Target", "Wasteland 2 Accessibility Mod for the Fan-Made Patch" };

        private static readonly string[] SpeechCalls = { "Speak", "SpeakInterrupt", "SpeakDirect" };
        private static readonly string[] LogCalls = { "Debug", "Info", "Msg", "Warning", "Error" };

        private static readonly Regex Words = new Regex("[A-Za-z]{2}");
        private static readonly Regex Sentence = new Regex("[A-Za-z]{2,}[,.:]? [A-Za-z]{2,}|^[,.] ?[A-Za-z]{2}");

        private static bool IsName(SyntaxToken token, string[] calls)
        {
            return Names.Contains(token.ValueText) || token.ValueText.StartsWith("<@>") || token.ValueText.StartsWith("#") ||
                   calls.Contains("OnButtonDown") || token.Parent.Parent is BinaryExpressionSyntax parent &&
                   (parent.IsKind(SyntaxKind.EqualsExpression) || parent.IsKind(SyntaxKind.NotEqualsExpression)) ||
                   token.Parent.Ancestors().Any(node => node is AttributeSyntax);
        }

        private static IEnumerable<string> Misplaced(string name, string source)
        {
            SyntaxNode root = CSharpSyntaxTree.ParseText(source).GetRoot();
            foreach (SyntaxToken token in root.DescendantTokens())
            {
                if (!token.IsKind(SyntaxKind.StringLiteralToken) && !token.IsKind(SyntaxKind.InterpolatedStringTextToken))
                    continue;

                string[] calls = token.Parent.Ancestors().OfType<InvocationExpressionSyntax>()
                    .Select(call => call.Expression.ToString().Split('.').Last()).ToArray();
                if (IsName(token, calls)) continue;

                bool forSpeech = calls.Any(SpeechCalls.Contains) && Words.IsMatch(token.ValueText);
                bool forLog = calls.Any(LogCalls.Contains);
                if (forSpeech || (!forLog && Sentence.IsMatch(token.ValueText)))
                    yield return name + ":" + (token.GetLocation().GetLineSpan().StartLinePosition.Line + 1) + " " + token;
            }
        }

        [Fact]
        public void NoSentenceStandsAnywhereElse()
        {
            string[] found = Sources.Files().Where(file => !OwnTables.Contains(Path.GetFileName(file)))
                .SelectMany(file => Misplaced(Path.GetFileName(file), File.ReadAllText(file))).ToArray();
            Assert.True(found.Length == 0, string.Join("\n", found));
        }

        [Theory]
        [InlineData("ScreenReaderManager.Speak(\"Loot\");", 1)]
        [InlineData("parts.Add(\"not enough points\");", 1)]
        [InlineData("parts.Add($\", level {level}\");", 1)]
        [InlineData("ModLog.Debug(\"not for the player\");", 0)]
        [InlineData("screen.OnButtonDown(\"Select Player 1\");", 0)]
        [InlineData("ScreenReaderManager.Speak(name == \"useItem\" ? ItemTexts.Read : ItemTexts.Drop);", 0)]
        [InlineData("ScreenReaderManager.Speak(ItemTexts.Loot);", 0)]
        public void TheRuleSeesTheDifference(string statement, int misplaced)
        {
            Assert.Equal(misplaced, Misplaced("Test", "class C { void M() { " + statement + " } }").Count());
        }

        [Fact]
        public void EveryTextIsSaidSomewhere()
        {
            string mod = string.Join("\n", Sources.Files().Select(File.ReadAllText));
            IEnumerable<string> texts = typeof(CommonTexts).Assembly.GetTypes()
                .Where(type => type.Namespace == typeof(CommonTexts).Namespace && type.Name.EndsWith("Texts"))
                .SelectMany(type => type.GetMembers(BindingFlags.Public | BindingFlags.Static)
                    .Select(member => type.Name + "." + member.Name)).Distinct();
            Assert.Empty(texts.Where(text => !Regex.IsMatch(mod, @"\b" + Regex.Escape(text) + @"\b")));
        }

        [Fact]
        public void OneIsNotMany()
        {
            Assert.Equal("Added 1 piece of junk to sell", ShopTexts.AddedOfJunkToSell(1));
            Assert.Equal("Added 2 pieces of junk to sell", ShopTexts.AddedOfJunkToSell(2));
        }
    }
}

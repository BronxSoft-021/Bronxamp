# Bronxamp project guidance

For every new or changed user-facing feature, update the in-app Help before release. Edit the matching Serbian topic in `Prikaz/PomocProzori.cs` and the English topic in `Prikaz/PomocEngleski.cs` together. Use the labels shown in each language, check the instructions against the current interface, and verify that users can find the topic through Help search in both languages. Run the Help checks with `dotnet run --project Testovi -- "pomoć:"`.

For public documentation and release notes, write English first and Serbian second. See [the roadmap](ROADMAP.md#help-and-translation-check).

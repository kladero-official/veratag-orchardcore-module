using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "vera[tag]",
    Author = "Kladero GmbH",
    Website = "https://vera-tag.com",
    Version = "1.0.0",
    Description = "Language-aware AI content disclosures, synchronized with the vera[tag] platform.",
    Category = "Content Management",
    Dependencies = ["OrchardCore.Admin", "OrchardCore.BackgroundTasks", "OrchardCore.Navigation"]
)]

using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "vera[tag]",
    Author = "Kladero GmbH",
    Website = "https://vera-tag.com",
    Version = "1.0.0",
    Description = "Synchronize and deliver language-aware AI content disclosures.",
    Category = "Content Management",
    Dependencies = ["OrchardCore.Admin", "OrchardCore.BackgroundTasks", "OrchardCore.Navigation"]
)]

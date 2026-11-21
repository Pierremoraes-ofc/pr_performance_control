using System;

namespace Master.Services
{
    public static class AsciiArtService
    {
        // Logo oficial {PR} PIERRE em formato ASCII Neofetch
        public static readonly string[] PrLogoNeofetch = new string[]
        {
            @"       ___                   ___       ",
            @"      /  /   ____     ____    \  \     ",
            @"     /  /   / __ \   / __ \    \  \    ",
            @"    |  |   / /_/ /  / /_/ /     |  |   ",
            @"    |  |  / ____/  / _, _/      |  |   ",
            @"     \  \/ /      /_/ |_|      /  /    ",
            @"      \___/                   \___/    ",
            @"             P I E R R E               "
        };

        // Logo oficial {PR} PIERRE em formato ASCII Bloco Shaded
        public static readonly string[] PrLogoBlock = new string[]
        {
            @"    {██████                   ██████}   ",
            @"   {███████   ██████   ██████  ███████}  ",
            @"  {████████  ████████ ████████ ████████} ",
            @"  {███  ███  ███   ███ ███   ███ ███  ███}",
            @" {███   ███  ████████  ████████  ███   ███}",
            @" {███   ███  ███       ███  ███  ███   ███}",
            @"  {███  ███  ███       ███   ███ ███  ███}",
            @"  {████████  ███       ███    ██ ████████}",
            @"   {███████                      ███████} ",
            @"    {██████   P I E R R E        ██████}  "
        };

        // Logo em formato compacto para cabeçalho de tabelas Conky
        public static readonly string[] PrLogoCompact = new string[]
        {
            @"   { __   _   __   __ }   ",
            @"   {/ /  /_) /__)  \ \}   ",
            @"   {\_\ /   /  \   /_/}   ",
            @"        P I E R R E       "
        };

        public static string[] GetLogoLines(int variant)
        {
            return variant switch
            {
                1 => PrLogoBlock,
                2 => PrLogoCompact,
                _ => PrLogoNeofetch
            };
        }
    }
}

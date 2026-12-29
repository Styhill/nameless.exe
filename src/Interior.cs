// Les détails de l'habitacle, dans le repère de la voiture (conducteur à gauche, l'avant vers -z).
using System;

namespace Nameless
{
    static class Interior
    {
        static Col C(int rgb) { return new Col(rgb); }

        public static void Draw(float time)
        {
            var leather = C(0x4a3830); var fabric = C(0x3a3448); var stitch = C(0x9a8468);
            var plastic = C(0x23202e); var dark = C(0x14121c); var chrome = C(0xaab0c0);
            float jolt = (float)Math.Sin(time * 17) * 0.003f;

            // plancher et tapis (sans eux on voyait la route sous ses pieds)
            Gfx.Material(8);
            Gfx.Box(0, 0.22f, -0.3f, 1.86f, 0.05f, 2.2f, dark);
            foreach (int s in new[] { -1, 1 })
            {
                Shapes.Soft(s * 0.46f, 0.255f, -0.55f, 0.56f, 0.02f, 0.62f, 0.006f, C(0x2c2634));
                for (int i = 0; i < 5; i++) Gfx.Box(s * 0.46f, 0.268f, -0.78f + i * 0.1f, 0.44f, 0.006f, 0.018f, dark);
            }

            // ------------------------------------------------ siège passager
            Gfx.Material(8);
            Shapes.Soft(0.47f, 0.54f, 0.04f, 0.6f, 0.16f, 0.64f, 0.07f, leather);                 // assise
            Shapes.Soft(0.47f, 0.625f, 0.03f, 0.36f, 0.05f, 0.56f, 0.022f, fabric);
            foreach (int s in new[] { -1, 1 })
            {
                Shapes.Soft(0.47f + s * 0.25f, 0.63f, 0.04f, 0.11f, 0.1f, 0.62f, 0.048f, leather); // bourrelets
                Shapes.Rod(0.47f + s * 0.185f, 0.652f, -0.24f, 0.47f + s * 0.185f, 0.652f, 0.3f, 0.004f, stitch);
                Shapes.Soft(0.47f + s * 0.25f, 0.98f, 0.46f, 0.11f, 0.68f, 0.17f, 0.05f, leather);
            }
            Shapes.Soft(0.47f, 0.95f, 0.5f, 0.52f, 0.74f, 0.13f, 0.06f, leather);                   // dossier
            Shapes.Soft(0.47f, 0.95f, 0.43f, 0.34f, 0.6f, 0.04f, 0.018f, fabric);
            for (int i = 0; i < 5; i++) Shapes.Rod(0.31f, 0.72f + i * 0.11f, 0.405f, 0.63f, 0.72f + i * 0.11f, 0.405f, 0.004f, stitch);
            foreach (int s in new[] { -1, 1 }) Shapes.Rod(0.47f + s * 0.07f, 1.3f, 0.5f, 0.47f + s * 0.07f, 1.42f, 0.5f, 0.012f, chrome);
            Shapes.Soft(0.47f, 1.46f, 0.49f, 0.27f, 0.18f, 0.11f, 0.05f, leather);                  // appuie-tête

            // la ceinture, rangée contre le montant, et sa boucle
            Shapes.Rod(0.86f, 1.45f, 0.42f, 0.8f, 0.66f, 0.3f, 0.016f, 0.016f, dark, 6);
            Shapes.Soft(0.17f, 0.64f, 0.24f, 0.05f, 0.1f, 0.04f, 0.012f, dark);
            Gfx.Box(0.17f, 0.695f, 0.24f, 0.028f, 0.012f, 0.02f, C(0xb8323c));

            // sur le siège : la carte postale vierge, un stylo, une écharpe
            Gfx.Material(0);
            Gfx.Box(0.45f, 0.658f + jolt, -0.07f, 0.3f, 0.006f, 0.2f, C(0xece5d2), 17);
            Gfx.Box(0.45f, 0.663f + jolt, -0.07f, 0.004f, 0.002f, 0.17f, C(0x8a8798), 17);           // le trait du milieu
            for (int i = 0; i < 3; i++) Gfx.Box(0.52f, 0.663f + jolt, -0.085f + i * 0.035f, 0.09f, 0.002f, 0.003f, C(0x9a97a8), 17);
            Gfx.Box(0.565f, 0.663f + jolt, -0.155f, 0.045f, 0.002f, 0.055f, C(0xb8434f), 17);        // le timbre
            Shapes.Rod(0.25f, 0.668f + jolt, -0.19f, 0.41f, 0.668f + jolt, -0.23f, 0.008f, C(0x24365a));
            Shapes.Rod(0.41f, 0.668f + jolt, -0.23f, 0.435f, 0.668f + jolt, -0.236f, 0.008f, 0.001f, chrome, 8);
            Gfx.Material(8);
            Shapes.Rod(0.34f, 0.69f, 0.28f, 0.66f, 0.69f, 0.2f, 0.05f, 0.042f, C(0x9a3444), 12);
            Shapes.Rod(0.66f, 0.69f, 0.2f, 0.7f, 0.66f, -0.02f, 0.042f, 0.03f, C(0x9a3444), 12);
            for (int i = 0; i < 6; i++) Shapes.Rod(0.69f + i * 0.008f, 0.66f, -0.02f, 0.69f + i * 0.012f, 0.645f, -0.08f, 0.004f, C(0xc8a060));

            // ------------------------------------------------ console centrale
            Gfx.Material(0);
            Shapes.Soft(0.03f, 0.45f, -0.2f, 0.24f, 0.36f, 0.9f, 0.05f, plastic);
            Shapes.Soft(0.03f, 0.66f, -0.62f, 0.26f, 0.2f, 0.22f, 0.04f, plastic);
            Gfx.Material(7);
            Shapes.Rod(0.03f, 0.63f, -0.34f, 0.03f, 0.8f, -0.39f, 0.014f, chrome);                   // levier de vitesses
            Gfx.Material(8);
            Shapes.Ball(0.03f, 0.83f + jolt, -0.398f, 0.038f, 0.045f, 0.038f, leather, 16);
            Shapes.Rod(0.03f, 0.63f, -0.34f, 0.03f, 0.69f, -0.355f, 0.05f, 0.02f, leather, 12);     // soufflet
            Gfx.Material(0);
            Shapes.Rod(0.09f, 0.66f, -0.08f, 0.09f, 0.73f, -0.26f, 0.018f, plastic);                 // frein à main
            Gfx.Box(0.09f, 0.737f, -0.275f, 0.022f, 0.012f, 0.022f, chrome);
            // porte-gobelet et café à emporter
            Shapes.Ring(-0.02f, 0.645f, -0.01f, 0.05f, 0.009f, chrome, 1, 18);
            Gfx.Cyl(-0.02f, 0.6f, -0.01f, 0.038f, 0.048f, 0.13f, C(0xd8cfc0), 16);
            Gfx.Cyl(-0.02f, 0.645f, -0.01f, 0.044f, 0.047f, 0.045f, C(0x8a5a3c), 16);
            Gfx.Cyl(-0.02f, 0.73f, -0.01f, 0.051f, 0.047f, 0.018f, dark, 16);

            // ------------------------------------------------ planche de bord
            foreach (float x in new[] { -0.78f, -0.01f, 0.76f }) // aérateurs
            {
                Shapes.Soft(x, 0.965f, -0.655f, 0.14f, 0.075f, 0.035f, 0.012f, dark);
                Gfx.Material(7);
                for (int i = 0; i < 4; i++) Gfx.Box(x, 0.94f + i * 0.017f, -0.636f, 0.12f, 0.004f, 0.006f, chrome);
                Gfx.Box(x, 0.965f, -0.632f, 0.008f, 0.06f, 0.008f, chrome);
                Gfx.Material(0);
            }
            Shapes.Soft(0.6f, 0.77f, -0.66f, 0.46f, 0.15f, 0.04f, 0.012f, C(0x302b40));              // boîte à gants
            Gfx.Material(7);
            Gfx.Box(0.6f, 0.81f, -0.636f, 0.09f, 0.018f, 0.01f, chrome);
            foreach (float x in new[] { -0.02f, 0.07f, 0.16f }) Gfx.Cyl(x, 0.74f, -0.53f, 0.02f, 0.017f, 0.03f, chrome, 14); // molettes
            Gfx.Material(0);
            Gfx.Box(0.29f, 0.755f, -0.525f, 0.022f, 0.022f, 0.01f, Gfx.Glow(0xee4a3a));              // feux de détresse

            // volant : colonne, commodos et clé de contact
            foreach (int s in new[] { -1, 1 })
            {
                Shapes.Rod(-0.3f, 0.93f, -0.56f, -0.3f + s * 0.2f, 0.95f, -0.53f, 0.012f, dark);
                Shapes.Ball(-0.3f + s * 0.2f, 0.95f, -0.53f, 0.017f, plastic, 8);
            }
            Shapes.Ring(-0.17f, 0.82f, -0.55f, 0.022f, 0.005f, chrome, 0, 14);
            Shapes.Rod(-0.17f, 0.8f, -0.55f, -0.17f + (float)Math.Sin(time * 3) * 0.006f, 0.74f, -0.545f, 0.006f, C(0xd9a04a));

            // ------------------------------------------------ portières et pavillon
            foreach (int s in new[] { -1, 1 })
            {
                Gfx.Material(8);
                Shapes.Soft(s * 0.91f, 0.82f, -0.05f, 0.04f, 0.26f, 1.05f, 0.015f, fabric);
                Shapes.Soft(s * 0.88f, 0.73f, 0.02f, 0.1f, 0.055f, 0.6f, 0.022f, leather);           // accoudoir
                Gfx.Material(7);
                Shapes.Rod(s * 0.88f, 0.93f, -0.36f, s * 0.88f, 0.93f, -0.22f, 0.013f, chrome);      // poignée
                for (int i = 0; i < 3; i++) Gfx.Box(s * 0.87f, 0.762f, -0.14f + i * 0.055f, 0.03f, 0.008f, 0.035f, chrome); // lève-vitres
                Gfx.Material(0);
                Gfx.Cyl(s * 0.89f, 0.4f, -0.62f, 0.01f, 0.01f, 0.01f, dark, 8);
                for (int r = 1; r <= 4; r++) Shapes.Ring(s * 0.885f, 0.55f, -0.55f, r * 0.028f, 0.004f, plastic, 2, 18); // haut-parleur
                Shapes.Soft(s * 0.43f, 1.83f, -0.56f, 0.42f, 0.025f, 0.17f, 0.008f, plastic);        // pare-soleil
            }
            Gfx.Box(0, 1.875f, -0.36f, 0.14f, 0.018f, 0.08f, Gfx.Glow(0x8a7a5a));                    // plafonnier
            // un sapin désodorisant pend au rétroviseur
            float sway = (float)Math.Sin(time * 2.4f) * 0.02f;
            Shapes.Rod(-0.08f, 1.76f, -0.65f, -0.08f + sway, 1.66f, -0.65f, 0.002f, C(0xb8b4c8));
            for (int i = 0; i < 3; i++)
                Shapes.Rod(-0.08f + sway, 1.655f - i * 0.028f, -0.65f, -0.08f + sway, 1.62f - i * 0.028f, -0.65f, 0.008f, 0.03f + i * 0.008f, C(0x2f7a50), 8);
            Gfx.Material(0);
        }
    }
}

using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class EpisodeTwoItemUseSelfTest
{
    const string SourceHash = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e";
    const string TimeEffectTrapFixtureHash = "6c8bd90b4dc0d3cad7a5c58c12eff1941497f0f2fc9188fc49d4a7924b80846a";
    const string ResultHash = "a8c142b1334a114c5ead9476dfede776ae9379e43483e2b644bd05e50613ee7e";
    const string RestoreAttributeResultHash = "faec307b9bb8b9b973e90633c0b84857fff992cba9992f6258191552708b21a7";
    const string StatChangePotionResultHash = "82cc5ed7468479f6d50db1dc94fb07df8e87645951c431205934710860df6c59";
    const string SpellCastResultHash = "79ac58f23bd0a735423592b265e82ea06eead3ab645477a1f93d0bbff86810be";
    const string LevitationSpellCastResultHash = "49055c5790e22672c41f3c546a1d46c917b43076fbd446082166eaf48a632224";
    const string HealMediumSpellCastResultHash = "7beac74c4ef5715976ae1929e419555aae6648ffc766e75635fd672d62844aef";
    const string HealMajorSpellCastResultHash = "4f61e93d4b328653cadd3e85da486d68ff34b5681adde1ecbc53044348c4604d";
    const string IdentifySpellCastResultHash = "619ed8bf41d0496d210967e5b8a6fafc3361c03388d998e3aed551ba86a7ff7a";
    const string HealingSpellCastResultHash = "a0a5a0d518a7572095fcca461b4ef6022c21f4f597f08827c85eee8f69098297";
    const string RemoveCurseSpellCastResultHash = "46bf248cd27f06c6383871df280f79498bcb9b8a0860c3ae75c3cdc06ab541f6";
    const string PhaseDoorSpellCastResultHash = "2cca1e4b5b35040844f3504c4e929dd5995a193f85d41bac265d076cfca1c269";
    const string TeleportSpellCastResultHash = "85de777b5c97f4de7db37527e49bd1213ab913e7ba6e0cb3a99ebc0225138fb7";
    const string TeleportRoomEventResultHash = "a8e1302f219aa952a9e8c4e6c6f9e20cfe368b24aa25f640886e5d9dcbb6096b";
    const string NeutralizePoisonSpellCastResultHash = "25b99acf0da89d2bf706245c4503eec9970156547a3d669d6c8926e74e0070ea";
    const string DetectTrapsSpellCastResultHash = "0651eaf6ecacde3c4339a3101d576dbd8f5976d9db6f6e1dac2fe113a63a94cf";
    const string DetectObjectsSpellCastResultHash = "5e2700329a761cfd14dc1989b884aca085dece48f2bf8ff44742bd8b58c7d406";
    const string DetectMonstersSpellCastResultHash = "458158035913a97bb36ea6bde92816ff86c8d4d68cf6a40c748b9548c973f271";
    const string ShieldSpellCastResultHash = "80dd6b5c3a71986c3ba7bd7f38752d3c0b681ea21af432b4cd4c7f2e75db8a65";
    const string ResistanceSpellCastResultHash = "24180393535752f5dd2eb9b48da0c200e7bac884b095f9697854a0539180666e";
    const string ResistanceSpellStackingHash = "df5ca3659230619ec94c97cf47d718f48204e144a3d52426170b4a533023b06b";
    const string ResistanceSpellMixedHash = "8a827040a31d27c11af84ca118dfdb5df786c488f78a6283f2b4db9143c8a52e";
    const string RuneOfReturnSpellCastResultHash = "a3192e079b66690db5d828ac70a8806c452bc8890cf1248fc03f81b894ed24fa";
    const string SpellOverdrawResultHash = "ac50d1ee855b4b56aad0df2a591c48462875da7dc2f284fa0a3bc41c15291553";
    const string LightSpellResultHash = "fea1e229894da903b9b1a861d07f1bfcbd0ca89a35781155ac240a664f5f80ff";
    const string ClairvoyanceSpellResultHash = "ecaf0fb3bdad8d180b1d6199d7d357e8c490dd6289c69496ca11f84b1f509a31";
    const string MagicArrowSpellResultHash = "273768fb5f98aae3ceffc03341fbd61292f017f894f2db88a14741323c9f9984";
    const string ColdBoltSpellResultHash = "cd478fc8937ba14ac53c0a48965ddb10f0fe468832b6422d09a241f9f9b1b0cf";
    const string FireBoltSpellResultHash = "8e824b084152b8e893938a5e597bbd54c3736af7aa54ac7b95fa39db6f77c18e";
    const string LightningBoltSpellResultHash = "008553ca602d3297e3712bbd421ee7ca89309da23508bdbda279f574739774cf";
    const string ColdBallSpellResultHash = "aea2129786fb618205d3ef9eb740c1291835d6ba43d26d0d3136eddf1704339c";
    const string SleepMonsterSpellResultHash = "e2fddfe58c3c23b3c1ce85b094640a3d01798762094e73c472bf58c009246813";
    const string SlowMonsterSpellResultHash = "3671cea023dcef94a31a6e2e10da06f5422f650490bda09550380929e4f745bf";
    const string FireballSpellResultHash = "e35adc5da193676cf32f355f5e89da14467d0984302da6c4b9b7b6f6560edee7";
    const string BallLightningSpellResultHash = "a7f19a8e77df43e9393d3ea752c147921b39aced570d1f193175071f1408e4a7";
    const string HasteMonsterSpellResultHash = "934f59d7aec8379fda87ef59f19bd0a4ce299b5fc7dfa5f37fc3e163f9d7b0ea";
    const string TeleportAwaySpellResultHash = "2e84cb2daf2d2f506c212f91cce69a24e7d9f9409ced3ec55ee47d5c3a617cc7";
    const string CloneMonsterSpellResultHash = "f2ccd7c02f43f32438faecdea9e21a699bfedd1e2ac8a631f7e3b44d6b56b186";
    const string CreateTrapsSpellResultHash = "ce8e39bee21abc3504fdf54dfad57a26e17a2608a39af081f11e897b8e5aaf00";
    const string TransmogrifyMonsterSpellResultHash = "a47fa8d5b07a7d4be6399cfc51c1b009d3836d3b85d9537853e46807049b071c";
    const string GeneratedTeleportScrollUseResultHash = "d5a6b594d75a8a82d8814b736d42e6228aa9de05a17977d5923cb63b4c020b98";
    const string GeneratedTeleportScrollTargetResultHash = "369cef853f5a9dd196908d75e338d002d476c7dfed1a708168c1d6375e573e97";
    const string GeneratedLevelFourTeleportUseHash = "5a02e4bc4479aa4ea2dc59561bd5caf0508a7ddfd67dbc642195220071a8ff1d";
    const string GeneratedLevelFourTeleportTargetHash = "1c40afa8e293581d42d972437ae32aaf40e6464489b4e82887656ba4c12eb329";
    const string GeneratedLevelFiveTeleportUseHash = "1e9245428fc9fbad9f09d37b38aef814dd5d7ead33aea0c676fedb3ea05d3ae6";
    const string GeneratedLevelFiveTeleportTargetHash = "d4e368522367752edcea08fcee19de6d602858964d7e44b468c0b0ba0d1af705";
    const string GeneratedFloorItemUseLevelThreeFixtureHash = "1b4223915bb474a7361cdcf4f6d6ae71f5fd7234fcc9326f576df135c53a5c68";
    const string GeneratedFloorItemUseLevelThreeResultHash = "9a83d5050110b17ad13fc9efef0832f9f2fd5c04f320977898feadd186262825";
    const string GeneratedFloorItemUseLevelFourFixtureHash = "f625f2ede1b7881e33156b862115362860ef9c58270ff037092be8619c0d196c";
    const string GeneratedFloorItemUseLevelFourResultHash = "a233cd3b6a195e4d1fd4597c7833efb3a130910c6485f0264e78650b0a64a672";
    const string GeneratedFloorItemUseLevelFiveFixtureHash = "aaf1aa32d8ab0c1e634e412c497518e47011a071020e1cc55127cecad61cfed2";
    const string GeneratedFloorItemUseLevelFiveResultHash = "2761fda96f6fdb617e6e9e2e7d6194f51272590bd43cd965509af2c6feba9192";
    static readonly string[] GeneratedFloorShieldScrollFixtureHashes =
    [
        "ec9f36c7339d4202772c8fc1d97ca486f0792acf58274436033fdc7c4352882f", "7abf619f40b216a20617c01f1c813ffcd02e400a7a1f390a6e703a29b5954bba",
        "a751e9e1240778acf6b39a7aea1719c8428572addc9e2c99c4512d8383dffaa7", "149c349f46e1c903e1cb9ab23793d1859d4f94e032313904fbc005c7c5a8667d",
        "eda1af6801295b6e31676ad28a9365c8da308caeca6342293771abd11fae9486", "15452c3a3a6a9166b726d0898cf39d5d886a23d132fc2ee845ecbb136b51f9d1"
    ];
    static readonly string[] GeneratedFloorActorfulShieldScrollFixtureHashes =
    [
        "45d7a0c648771ef29407a75c3adb8cbb6a990069f3df0918cb647cd44af73308", "4ed7fb1a67f9aab8aa7fc928b7f52275f9633fd1d71e6847cf983f943d77a597",
        "dd8bba4b2e025b02efbea435284778c4e7f94ac84433c084a4b40a9a6f446c2f", "a5e95c1150857ca15fbb40d87848b923f2179dffd124ff2ca25d296011d6daa0",
        "cf550ffa1f1be3be39189d3ea16ac0dfad553624dea18a82898fb1155d3b80aa", "8f474630c148c8a8e9f8d159d9739d4ff0368fde9a9737c0d6c2c1a2dffadd0c"
    ];
    static readonly string[] GeneratedFloorActorfulShieldScrollRepeatFixtureHashes =
    [
        "ccff162b7385db4e85293d3c1e6c7ef5577921346011979bf881ee0e4e81e550", "02c9cfe0be7a13435febdce7ee55ba5856a2961428526aa56061b80ba21655f3",
        "08e5ffd1a0bc1d50f40e10e87df811ddce2a1a36ead49913c50e5556229e7fa0", "01a9607529c41ba0afb3a2d042ef48ba8f0a1a52cee1459ab163d40f1c72c0cb",
        "f069969e39bfd719bf3df86c55e29f82a9725329f9418373a297864a82474d38", "a3c5fd556d1fbd9a237786fa2847e1937274c4e48955c95685eba16e67cb95d9"
    ];
    static readonly string[] GeneratedFloorActorfulShieldScrollThirdUseFixtureHashes =
    [
        "c94646522e458eeb5cdfedaf6f0743b4eb4072b916289736ac754f1d5d448228", "510c6c0ea18aabfe3536313a08315f78a1f9036fd90032ebc3d638af9421f803",
        "fd812831ccce7acd00f308304792bf7d706bcbbe69fb8b09a8f094d9fc233e8f", "b4b9d4d121dc830dd01199e943b272a02874e889c202c08fbb04bcc932a84f44",
        "df90c1aa2ed395d87dc5c2edec070d8745c58b1ad91e72953233bf4b2d078d42", "04acda52e5d122040de176245051f24276dfb9cc53148b39d1834891e37b137a"
    ];
    const string GeneratedFloorActorfulShieldFourthUseFixtureHash = "198e52cbcc5885a14e5abf3675009876509babff18ded7867e47068c925a60d9";
    const string GeneratedFloorActorfulShieldFourthUseResultHash = "5be613ef579618bd5eb8719ceb64109d1cda16b306f83009867b2933e9fab203";
    static readonly string[] GeneratedFloorActorfulShieldFourthUseExtraHashes =
    [
        "a6fa6dbff2c1d94ee09ab12b2c5e8a66df9e88d54f43a0129492d3ace46a6af4", "00b9a6e8dbe7dd0a87af1f0c725aca6eabfb0697e50f62e0664ff407420ba31a",
        "c114849fc50f64f68c4b42762022c042adc5cfa614b263b91c4ef5885d1e2dee", "3310d45998019192692f889dc85ee7469ea43403a8c1dd95c03acd83830be1a3"
    ];
    static readonly string[] GeneratedFloorActorfulShieldFifthUseExtraHashes =
    [
        "285c913868614f8dd6902c94ae4c64972c6d2508fadbacb2febf381cdb760d3e", "3529e8301023c876dc28eb26a1420308c646142dfd5df5cd170b754b038fd7d9",
        "e2d647a53f25d1e748c593c7dd663902e22ae5f665d841bceffc0d22d89770a5", "fcf7d5b85e6775c3001d5b12f425bbfbd4896a09d4de3aa467d3bd682de03cdf"
    ];
    static readonly string[] GeneratedFloorActorfulShieldSixthUseHashes =
    [
        "8a7c078ad00e766380d427e0116ccedfc904586daa9c47b95f75a466e753dafc", "2709f2acdce1e12847cecabef3917c20eb4fcd5ecaf14a6f74337e42a5693688",
        "f30d2815d662d0a34c6d3e98e9ea6500e35e334ae71927e7382932f56ce6a8aa", "abc73616884f19cc15244d155caa406b9219fed14ca57a1c2a1a075ec9d27aff",
        "07ea5be62f4f70770df2971885d3c282c6d32c6bd65a0c7de07ab889a0b7e6cb", "562f0a1091da8e29527d66a8506bb2d1ad37ff0f3dcc4ce2ddab2fd2542999ab"
    ];
    static readonly string[] GeneratedFloorActorfulShieldSixthUseTraceHashes =
    [
        "e554bad83f00953b98325bbabbf4a0bae1f0228f9b0d2b3b98314ced06902ce2", "209bb793ff6c1a1b7b322e88b307ee13399f093378469dca4642a90698ee14a8",
        "296c286dc3d19290b6184ac8b2bb1b604597662614a6819fb75abbc8cf35e2b0"
    ];
    const string GeneratedFloorActorfulShieldFifthUseFixtureHash = "1a7c90eeda1cc74e95b879137c0120b2240d1249b291ba1616e9136f36a80442";
    const string GeneratedFloorActorfulShieldFifthUseResultHash = "60b97eeb7cb5dfecb3e26e5c55be9f46f77b61ed8788395d25dbac6ad6ec6e56";
    const string GeneratedFloorShieldScrollRepeatHourFiveFixtureHash = "0849c11846f54ce4a0fcc1ed92e00acd3fb9f8ccd815553a45d1fbfdeee6c9f0";
    const string GeneratedFloorShieldScrollRepeatHourFiveResultHash = "2e09780274352c33a177ba09c6e28fd49f882defe39a587f07963ec750a9477f";
    const string GeneratedFloorShieldScrollRepeatDayFixtureHash = "6a9cc1fcb3e292a5ee974c8af8e0fb1d064ba7038007ae3357002c403079a132";
    const string GeneratedFloorShieldScrollRepeatDayResultHash = "1a68fd9c4b77a29b4374eb108929a774b63a10dea7ee590b06f75878c77dde63";
    const string GeneratedFloorHealingLevelThreeFixtureHash = "601dc9bc973f27a72113362c2d5ee59471dd78ec4971ac8920d57e0aca978336";
    const string GeneratedFloorHealingLevelThreeResultHash = "46e46ebe52a76fbedfd53ab42a18662cc8c3f57993603778efc66525c1fef9d1";
    const string GeneratedFloorHealingLevelFourFixtureHash = "c0183bf6e5145383675c223021febae45d5773d9444282a13515fcc9a2f71082";
    const string GeneratedFloorHealingLevelFourResultHash = "33c18564348d88e8ca5010da0b5878c82bdcac3cc6be3888aefdd1b406efd454";
    const string GeneratedFloorHealingLevelFiveFixtureHash = "c68bb22c122071051a6ed1b95dbecaf5ac5a7c8fa9afb56221bf1a068d49f44f";
    const string GeneratedFloorHealingLevelFiveResultHash = "0bc853e6d1315b63c30a4fd0c79af3e4270a01ebbeb003a92c316fe63d07ab12";
    const string GeneratedFloorActorfulHealingFixtureHash = "9964053530a404fb560a13d6d0a44261f902ba1ee06ad29c04ae17ad3627ee6b";
    const string GeneratedFloorActorfulHealingResultHash = "344553b38c69033f59b2149d8ce7a266e7f80f4cffa979cc6dfc535e5eabec9b";
    const string GeneratedFloorActorfulLevitationFixtureHash = "210b8a07065d54f67872fc1494550bd34eee594de4b4f503f34f7e1af81e20c5";
    const string GeneratedFloorActorfulLevitationResultHash = "53e9618574c3adb6ae871b6e336ec163f8212b84142df20cea02468ae07848e7";
    const string GeneratedFloorActorfulLevitationLevelFourFixtureHash = "cc00159d53c5cc6da0158de23dbd1067fde7f1dcd8f5b28e34a7686c7921efb0";
    const string GeneratedFloorActorfulLevitationLevelFourResultHash = "2d32a9a7ae142f334de71eb09a36e81d1f5a0c5ea17a62af16e36f1dac582ee5";
    const string GeneratedFloorActorfulLevitationLevelFiveFixtureHash = "2a77f2da6d1c09e8c4ba2df352718ba5b92651fa3c36373c942e11ed2550d2ba";
    const string GeneratedFloorActorfulLevitationLevelFiveResultHash = "c87a4ac0649b347a3d99280adfc768dd21170b5edf9934b3842d05b984657010";
    const string GeneratedFloorActorfulMonsterDetectionFixtureHash = "c1681dc0bacaaf39adba9187e8edceb021649258dc16c8bb13c6e0ba58f86962";
    const string GeneratedFloorActorfulMonsterDetectionResultHash = "cec73f75c853f9008a43371c8870542024b54e0706326e04d36552bdc8de2f7c";
    const string GeneratedFloorActorfulMonsterDetectionLevelFourFixtureHash = "2cd9db80752837405b7983e3a2ac8b67d69d9c0eb77813e854966194c535f8a9";
    const string GeneratedFloorActorfulMonsterDetectionLevelFourResultHash = "411df809cd4c0025d3cba1ae9ceadb06bb71a5d44a4dcb0129902f20847feb03";
    const string GeneratedFloorActorfulMonsterDetectionLevelFiveFixtureHash = "c813535fea36028c247d7da13d9c5523c47a03560f86d8836abb6c3d24665447";
    const string GeneratedFloorActorfulMonsterDetectionLevelFiveResultHash = "82415b45e76f2ab5d7083e6b005d63e70a56a8478eac066e1ed6aa320fb7c692";
    const string GeneratedFloorActorfulMediumHealingFixtureHash = "66aad2b4d98b54bd9277a09ad3cdbcf2acff9e04b31284fc35bb7a0e848bd35f";
    const string GeneratedFloorActorfulMediumHealingResultHash = "992945221a33246263f0354a4d066037050c0823f99348cf8f594cec55452ba8";
    const string GeneratedFloorActorfulMajorHealingFixtureHash = "f26420d50acd6562e9da1361bb305eec165158fda7577f734084e1f3d59f6782";
    const string GeneratedFloorActorfulMajorHealingResultHash = "626de3118c95d9339189f78894a0fe9cd82c1d2689c6ee88bd7f9e089d1998f7";
    const string GeneratedFloorActorfulHealingFixtureHash2 = "b68d2077ba7e7a36349ee2678260b15106c70d526d7e6c55804f22e1fa60b84c";
    const string GeneratedFloorActorfulHealingResultHash2 = "1b278447c6d8c8d12df40439020a36884c7b2d1e17c241a6b7a6b200562a7804";
    const string GeneratedFloorActorfulMinorScrollFixtureHash = "499eb8bd5916bab1b1ed6040d2294020b983ce7ed10c2901f3bb109db13f8a56";
    const string GeneratedFloorActorfulMinorScrollResultHash = "61bd70475a23fe48370f31e2f53414725a49578804005e596cb380d65904e81d";
    const string GeneratedFloorActorfulMediumScrollFixtureHash = "4c59a4beec1546bc955dbd89a69f09b5cbd17c04e319cb2d1d5fbc2c9310237f";
    const string GeneratedFloorActorfulMediumScrollResultHash = "7735de8e6216b3b2b81d411d1a7ae00f8869612633797ce6c69aa3bdaedd9218";
    const string GeneratedFloorActorfulLevelFourHealingFixtureHash = "d907924e27341c032115bf82d0af4e4f6ac500b1a793e77498f0013013749d9c";
    const string GeneratedFloorActorfulLevelFourHealingResultHash = "dec192b0904c19766fbf8bd85cf2f56616e97a72c83ffb3ac6b3dfd9e1a3ae7a";
    const string GeneratedFloorActorfulLevelFourMediumHealingFixtureHash = "a7fde8fa92f0b092780d39b97bf92020f236a84a12d11887b3938f5c1da57a08";
    const string GeneratedFloorActorfulLevelFourMediumHealingResultHash = "e50d1243824d8afeb2bf3125e842b48850130a18753f52bb2972b3476f24faf5";
    const string GeneratedFloorActorfulLevelFourMajorHealingFixtureHash = "d3854f791521e8c612a29d4ee2533501ebdffdda9d2ac494f703e212037c5d6e";
    const string GeneratedFloorActorfulLevelFourMajorHealingResultHash = "bca560d0efa24e851546a3461cbbe7acada8a193fe11717b6865f990ffce5e50";
    const string GeneratedFloorActorfulLevelFourHealingPotionFixtureHash = "32f7eb67e3dbf81f274ffb179ab98f32602d1527f7fda4d6a7ea3179a41ae583";
    const string GeneratedFloorActorfulLevelFourHealingPotionResultHash = "988edbe798d7c59fca10c46212fb421dbd15a1fbafb98a4b08f1ae9cec19029c";
    const string GeneratedFloorActorfulLevelFourMinorScrollFixtureHash = "325780094c073aa2b8c8a3bd088e0bf12f32c24c5b8cbdc63c5e134d74c643e9";
    const string GeneratedFloorActorfulLevelFourMinorScrollResultHash = "8d2e85cdf43b86457ae9a890ab40333bb9c318b82d56a37d8d7b8a189bc0776d";
    const string GeneratedFloorActorfulLevelFourMediumScrollFixtureHash = "f8072d2e8ba0fc8fd94d979d95a7ea0f922fa81cd7155bc844c62135498b4763";
    const string GeneratedFloorActorfulLevelFourMediumScrollResultHash = "54d7789c72cd7742c5b13e14bb91d92f95bd1bd8dede92c1e7bb54a12d398489";
    const string GeneratedFloorActorfulLevelFiveHealingFixtureHash = "eb2d01c9fe34d6be39fdc413e1cf0ac9ce56ea30bcde42fb4a717bcab85f311f";
    const string GeneratedFloorActorfulLevelFiveHealingResultHash = "cfd5895dfd73b81def453621824d9d2233b3346e7dd29cbfae3d973dacf2f860";
    const string GeneratedFloorActorfulLevelFiveMediumHealingFixtureHash = "f7ab01b9e97f61af8eaa8d107de769ae85ffc7392e01cdb95ff5f4b7c0076e5b";
    const string GeneratedFloorActorfulLevelFiveMediumHealingResultHash = "242d4ac087d6f2c35972c7bc7354a47b32f9e53af5c86b819ac7fbec2000f76a";
    const string GeneratedFloorActorfulLevelFiveMajorHealingFixtureHash = "493c9e7da7402e7b3e33778537282809f6c303ea4cd9ba89b488c37ea5920c42";
    const string GeneratedFloorActorfulLevelFiveMajorHealingResultHash = "1a6d5968b584e75fe9554d681daf1b684eabafb0d2cb98053787089e86399768";
    const string GeneratedFloorActorfulLevelFiveHealingPotionFixtureHash = "f2d19c3cf3e0be2110a67baea77c5116af06c76c4a3fffa9e1a6ae49012f27df";
    const string GeneratedFloorActorfulLevelFiveHealingPotionResultHash = "950878f04b25c9d1ac1ec981d64ee3ad7341444daa160a0d9963f419450029e4";
    const string GeneratedFloorActorfulLevelFiveMinorScrollFixtureHash = "27226dabafea79da0ff8744f2bf0ab1ceacbf7e686f31c8fc226e43ea1f938f0";
    const string GeneratedFloorActorfulLevelFiveMinorScrollResultHash = "cbaf387844f0234f8a6fc6b519f7dc239f74a21e077d716c1aa4260f7b59e978";
    const string GeneratedFloorActorfulLevelFiveMediumScrollFixtureHash = "85ec5a312c6485d257a39902aab0b68a1da9fce4ba406b6f0663611bf0e783c3";
    const string GeneratedFloorActorfulLevelFiveMediumScrollResultHash = "4d6dee5a4ffd60617612058cac034ff0a92f509570cd775cbe1618cbc7accd6e";
    static readonly string[] GeneratedFloorActorfulManaFixtureHashes =
    [
        "21e16511e33af6ddc995106fe4f7157c955c314fbd9d4f6799f61a62e7731091", "319e364c8f5b6fb40cb42531fbd998b5687a58f07eaa4b6e313d949f40f337c0",
        "93dc2b26e85c488045e0d58658b48af83435dc18b829aa85f02ae7a0a66ce2d6", "0131dfb4bdc515dadcb10b5e760903941a16bff7ee53e60dd18b12707ae9f9a6",
        "b0e138268814e8f1649c6e8f3fde7722bc117e05343cf80ba412b41834b6b2fc", "77a6b27c9ac4c465eae7280161cef042cbf656f6efcff8f23df63381e51c7a2b",
        "3084ff0b18d190450ee0566090583e392da461c82ec81393d42a7874c300a971", "154b15a83160896fa83956c97705cc41023916f602d3212c77cd8989945bb868",
        "dfaf3c51ef318684201506a0d051db089dd243d21e1a14c8551b176e831fa0f1", "9cfb36777b247d823f30faa4db1adf0464bdd9ed6981387c1f07621cef82adc6",
        "24d9fc163ca32ac692ab915da5fec6cb4eeb144bc8246b1f49bc51b60976ac7e", "3715e4577834ecad908fbde84bd613d21ce378dc553416bff75255cde7d0650c",
        "0b361ca633a2ab613a8893490063bf7265997cb76a18661ec85e8c0c4808899f", "b1a554b6fe853283e284a0507b6547dfcc9cecc6b343627d3391ce2e3e3e3df6",
        "b00778b0550071431176046f932243e41197dfffa3fef327042ecd4fde0b9066", "1dd46cab2a59fe026a8565b20f56aaf01be07503301526dbc84a130289f73299",
        "8d0e4a8ff91a4f0e295d759d10b93e6d13bc62e4e5d615ef9ea07f61a8e0c0fd", "4db67e2a1d1d4af33705367bfd14ea59c7b5846bbcecd359d60d12c5179c9a9a"
    ];
    static readonly string[] GeneratedFloorHealingFixtureHashes =
    [
        "7dac7ddb667fd8ea9c1c9ef537b1b0f4d40037641bdad4955b71c8ecd8660fbd", "cfc2b11c5384ad27fbf5bce9196bbc2e8625600ac6650a32a622bbc1700145b4",
        "c08f16c2603729a62be90ef930a81986edae85e3c5fc8bcd2359c8668f523737", "3cd0f7a750c08be11893328a7c1977b8fb4ad3ee715ffcdd6db39ca41b0fdf13",
        "edc9c4441b5b5ae97e192cf78eaeab9a341fc2d2d22444d5bd1a429e85f47e06", "65839fa075fe023c31cb7fcdffdbede50303d8a061944751181dd32b78a6e753",
        "7316b370465b0a998e07d5e200e2316acbc17ec4839b676e5f1ee7c7dbb4d0a3", "413d9c63d878b654e29383bc7b07c9acdfd129d67ed345f8bb31cbfcc190c81c",
        "c70eb5b86cf6ed25f2ec5644442f9817240dd095e07bc101841f15e1aa8baabd", "949745193797dbb1c35d0d2b68b612b99d07ed46aaf24af34e9dd349e12048ed",
        "b69e76eb51c13e71b194eba3a5f58e6e5778f0ff0090d1980a3031bd1df53c69", "1ed59af9b6071463cda505ed54d17a156118b04bdfaf701d6164e9cf5c5dad7f",
        "9e90bf076cf27b259368a18bdd999fbbebedbe7b087b96ec30ff6fa23884e58f", "a2ed3034a69f26721a4e30c8940effe4f1583b2924c6fbd2cea368718efa6028",
        "923974a493f184582c624f687de12b8171075b3b1247bd3dfbd4aa8b16804513", "e322193e83a0f5cb826b1dc6f8a7cbd34738a656942e160663ea62ddfc265e4a",
        "9b69946247d391298cf2bd23b986b7dabbebb349d3464348eb68f03de453ae6e", "5d08561e43d0bfe9554e845ddc7e2289ed469e1b385d78742a1afb8d9e3476a9",
        "768ad1fb17c717ff8e4c59478a43c1f537427073cfd5a5020ba7d4560a16a145", "c6ac8d85c3af81e21b85945c46b45864192d328feeffd9e3fe4fb2dd8b4830ee",
        "00907c66b47d9532507c1f2d668a6cad21929b76a7e7e1912bda55284aec53ee", "4034086ad023ad055c61653bb28b4a6092267d9e10dcf6f712cc7193b30b9806",
        "07c424d6c74e7db9daae862212cf02a010ce60038f272517145504b7bf3aad09", "d9a3f555307ddf0d41d7458640d5a8ff5e17ca9bd9788ed3b85cfe828233feda",
        "a985448de3e0e8787f04e0e2e543c6234806cf50afdd4eb9d8e7f42826f95955", "9776216b264f76f787a7fd207a531631097815c2842cc5c588f9967b3748e6ef",
        "2d1b0b7c311bfeac44e34c4ca28743910bdda96e25e19ad5d5272b6edae4dcf0", "b258c621f70910c7babfc2be6c679661759cf306176484896bf4c12a606216ed",
        "ca9d274dffbcf0c626fc90b7311b751402b5a302564bdf8a758fecd05fa28430", "e3b9a5b969a2b17beaf52a029fd70a9036854d21599d24c07e579126d52d49f6"
    ];
    static readonly string[] GeneratedFloorHealingOneHealthFixtureHashes =
    [
        "68a96317b805ec9dba7ad184ad8ec74fe6c23b6c5aff4a8683c79b5742fda233", "563f0ca18f9c8b59df7d1b1e52fc0e24d08c5c9c3cbc7bde9e8004b4ef4a092d",
        "9a381af887504fe018aeba523b7279a0aff165fbe32218407a8f1ce1ee313315", "1f1f6bf8b5b27b9c08d0e6b15616bdfb367db7355ac7d5f2f807dbe6e2a69596",
        "414e8d2a996bb47e6155db4dbb26f4844e8a8e9902def75c6767b23734fb577e", "532828d6f262028e6510d65bdfc7e142235415f9e63f7823e8d2a2c7f33bb811",
        "74d32eb1386dbacde3354132bc015c0c45d1b31ca847addbd729f8b957ad2489", "c20aafa1275a7a56399afff52c9514f93b7d14cf992b510e3083df03724d34e7",
        "01d9335d8e826d9710797e6eaa19e826d50506e05c47202f7cec066e460af251", "9647eb6df6d1f5c33c2d9f7836fea99b58af2f64e16ebaed8137b8077bc08a24",
        "67d9f3d471e950089d8419bcf5b60d38faab75e986e8881e8225b4cf8b6d8884", "6b88ae49ccd18c4d9040790510c1de7a58f0a99692d9c4a6e3a6fb6bd4ab3394"
    ];
    static readonly string[] GeneratedFloorHealingZeroHealthFixtureHashes =
    [
        "eb0f7b706bf78334cc0c6d62a2b6802d4f54d6f75e63d4ba300c9080422917d2", "678daf408fb3ce4a31aed0a3df382c196e641e98c241e9fc5a4cee5c7da00879",
        "3b9faabc927ffef868b520581e1a3cf664af622bce9497db8e03546fa96faa89", "bd737da6c93c2fce10297feeafebb54bcd818baa7ae734a4a299146df2476e3c",
        "9f0d1af7f97081218b483b3eba14b9618b0b3e04c88c2f2c3621d93d0418982e", "e8b50758f45924ab1dba1978ad33d8712bad4656824f4500d49ec7150ed8bfb8",
        "cb8736bb51181d0e3215d4bdac7343311f7303abef48facb9e2d68bdb5e9f731", "e9e4489492fb46139deb74d2b58439ec3875df49f0548d5704d8324c28754fa4",
        "b07d2e56050ac29a57adb215f703bcb0a781af25ab61695a7b8e4d9f97bf0322", "f7d10d44526d531a4807ad5f8b05819d181ea8dbf623cf1341e4432ca5f1df12",
        "e116447478ecc0cf7c3f6b2cadc110e50b15ad5939f177366b5821f7a2f8b23e", "b66cda94c9f89104b4d1d7e7c0023638d42ffed29f8ec2e6e35310f29aef2079"
    ];
    static readonly string[] GeneratedFloorManaFixtureHashes =
    [
        "84a0384dfaa2713c51e26400075fc706cccbf00ba4af678f66e300501efb1b51", "401b20339e9a1f7e9deb7cea20b892b18bbb7f521db5b9a1e4e63ececbfcb8fa",
        "63e809369b5b5c51046d1c73a00f6efbc1b88f17d4253ac36d543cea46306f6a", "94847131089fd1b44211d50a041fe00429d91f96234fa3ed87aae0cb76b52727",
        "5f31e1513ec39061bd817b3da979000e9eb7efdc37aa439560ff2e038803c1d7", "ae3cc334eb64c2b4266b0e060330286616d8c12b325367d31e48fa2303e38d06",
        "86ffe5082652f883d504637ebcb743d0e08458264cac14c6c2f7cf58af60a9d9", "ede1fb8f41a2ee0198b9753dfd35cf2a1f19e8bb6fae445b53eed14446e030a6",
        "ed2657122aedf78a5d733332331f79d9363564faad831435fa1f0a7ab72db086", "ff6cdbe8bb67b09a223f6d65d6e32fc1e5d00c5db5e745676d33bcb15a7cad36",
        "17e02a64cb54aaa762a1c73ca3d2c407f7212a42755fa096be51ab111406bd85", "6c2d29db3771d9fadb751a5f97ff1cfca687ea54f753bb9ea852f677958e735e",
        "75579701b018d18322b4d351e833aaa666010730c87c44293892bbdc260a78b9", "41616bd28afaf7b83eb8dedd9514ab5977fd41a77591237f215bf45c428a531a"
    ];
    static readonly string[] GeneratedFloorActorfulAttributeChangeFixtureHashes =
    [
        "2ae4705e59bfaf401720bb46832f31270c632860007e51022994a542bae803f6", "9d8fa8f59beca51fbf428e483e88f432d66ea8086db7f45cd82db72967ee9d05",
        "4017772d82afd4b18fd96c048cc116e1cc256d987d1b2f6d2a0c7b706e8b3503", "f088bad4078c1b0ab2d2f94c8f1a5cfc6dcbf9956ece72f9a571366af0cae93f",
        "5e8fcd95d49faeb53b8392d7481f600d29343bc096e8b466fe0b0c6e71449732", "9fec05934d202f19b375b78fc6702238f9ac724dfb0681ac5ae38a6dfc4294de",
        "0f3c8ac5783fddfd4d88375f19cb1f8223cee6f840e0f35b1d1c037fff453703", "c396ebb22299d9aa7ec2bc09a9dd1558776d9820577dd7733ce56fa18daf7d4f",
        "44966a0c7e597fbfd465ad1c20fa053af8cf2ef36981095b448b8d3d56c7db8b", "6b0a3f1134386204122b8d77e51f2e9469b410f697676886820db3f800ea9fce",
        "50f99aa78a7ba409619744cf5d7b82981669761f864e77f4116f615c16c0e49e", "f9820d49f8875bc5c325394b73a39d6bf72f44b84749ec16e382676c57c0d554",
        "723905ec5852083a765a3af88e583bb54b57f08b9b6dd792b49da85cfe6b92a8", "03563c10c3ac43fd429be06bfc26be47ab475ebaf0cec8405485f84e10b7b217",
        "72b2bd60555c231d94e6619bb31ea37e68c2409a9fa8fda47218c45c1454703e", "1ce3d791d992c7a18097974daa00658805452f3c7c2bf236b65b9eca2a44d028",
        "31c82318a4236484497289409cdea190e20db70c9812355cdc4f0979c28ed929", "3d10ee5b88d4fc4f5a51c4b5bad361242fd57f807762c0d36ae753e113ac67ad",
        "a15591f72f1dca233d21ef8ff2f9c4c52563165d26f39f7311ce930ce8805613", "53577413e9f2c7d0b63ac4da7a96af7d096cc2b01b02e30ecc7ce13553d48cd1",
        "e487624ba3916a225f34a43df6d3ceead53a5ea946da1e37a737eb9252fdb538", "c6d7129d82743b7f915dc2285c6629fa44072ea057e6a9e670560c24b68d79a9",
        "b2051519a2a03a2eb0c23d9ac8fda5ba9b3df0ddc8ec7501e70e7af07433d1c0", "deec15819f3d93b40da89cc541e7525b6e6d9dc8338b1ac3939f8cd5e76098d7",
        "a280f963d3ffbb5111d4f705d5789ed9868ac417fe4f4dfe9da8821a7c4d68c6", "0c90b73a7ea0a161a129c00d96c923b07462d7da4bc3a300c78ca754d091a6af",
        "5bf72716fa7886417e58e1234afcd6f95f99ace13bae70a0fca4c9918021fbe7", "c2c866a35b03da630064bab927632d40fd8d202dbc90a078b195930840d8fe12",
        "9143b7f6d7d1fc15c9f7e3ccfdf21fa08a2ac53b0ef5b688e9621f339d51e982", "9c12ac5c3435a47c781fcff291027db9f3d2e70fad667a80cd23d8f4f2f646d2",
        "ab9c0c7d0589025d039a83f714a00d0d4907d8e80d61556cad43849fc314f670", "2ecd56061fea9f2646c5fbd0fd6af0f1d84c26bb2d261822dd1eb3254597210d",
        "f8cf7ecc57ad95042a593c0a08d0086495b3a190c4b599de4d6dd6332fd4576b", "f9146b7f7e6e3ce2ea796d99bbe3d687a0db5184c8d2c92a5b91dca3cebc42e1",
        "011b0e5eb62cb4ab3f9ed884b249352a5f406b2cf3de80113937aa80804f847f", "63aabd3bb35644f62324f0bffc3adfabb98a071b2825cc03f648e52dba1ac5a4",
        "612eae43adcbefa8c6119b763d07e67e2564619d43ae0be068c063bec1fbec6a", "9e1b8603d3f665a2594fd68925cdaf6e2741af504a29d0bf91317da65748defd",
        "c3d1d36ba4486ed8cc01e243303cdcffd9c4085f8c98f83f01f9a7790c164e0e", "da282af08ae26a305aa09da8a52863a2f4e3f9d9502575c53469bb8690db5b7a",
        "17ae2cbe923058a9b10e24e412b586bcaff4ac28643f4c8f5f8b8452fb36c8a0", "3ef850ffbbd5967c91a3c5534a88f93eda4894f6a14809011485770eef90ddaf",
        "764f00e0894a158269d68c25e8f10ba582155403c1fb6c9b1e5ced833792b97b", "6ab293a2b4cc3e2e3a5680aadb9e643c058798ce4d24802a869063107a929454",
        "1c3bae0b9278e1059d41211c8e481046d512349bc8d188b06132787b80103654", "93435d10af1e9dc2cf376abc22cb28bb8e9caccc1381c94ccb53c17a7a936784",
        "8aaabf6c5803d549b8ee093f3af7feb3b2f961cfc3054d9223a495f73ef95dc5", "ce7bd8fca800258d1e558941c4ac6b6dc6fb317a66d714e5360c2ec9edb52259",
    ];
    static readonly string[] GeneratedFloorActorfulRestoreAttributeFixtureHashes =
    [
        "b2749f4f32d0e75169958efaae8ca3ecc3214abf4002a50ff0e569ff382ab6a6", "96949c492a426a36c80032a00aae6d8194d3919012d628117ad05b2eb7b2bd9c",
        "143ee631d0c02463a73e9f39004cc1cfb1a8b96c61913782dd6cacf6188c13ba", "46a8ec12f6ae93285979e443c3fa3f72eb627c24c09071bf500f3e452b41382c",
        "dbac4e3eb69ff7e4dd4f2453d4598625b1e654a8543b2e31feab12b644ddbe9f", "0682e9d24e5dcbd1bd3caa591e95cedd93b7d30705533fa0d93daf6006e712c7",
        "6bdb8a18deb5ab781e5b99343f2ceaca548ede3fc5a2dd79d5f2d497bb942f54", "3a26acf9a2096c6e9b098e1f503636033a187eb5904e9d221a7f7eb00641d8e2",
        "ef20b7c855c60d4b1e7e177c70088085e7b73962c0f62c96cbcf52858a7ab85d", "371eda6b811a7387b4a07ffb906ece6f6bf71561b28d4cd0128ef0bd79f64460",
        "aeae4f64421cbd1ab4980db051620311a076e5ffc41d9d2a055e976b778314e5", "aa0ba9d9f341747c3156b360614b2ef2408d8c57dc195236256b6af9af9c963c",
        "85e23ba4d645416dbb87ea96a5d4635cb789999b53115882982be1108cd91b4d", "ac73e51d09468f64635e548a53291817843b4d2134ead93644edab11b8ecba1c",
        "1ad6cf963d5b09114a40992b984e45fa4500a876b48a0853ce8ad773d80d111f", "a380567fc443e545d0ab501d30e8af92e22b1f6995e9e572ed57e5624d9599b3",
        "e2bff050b06f66d6ce14e8c30a7bfc749f822ce1b1ee2ef13bdbb35f15681f6c", "b7ae3ebee81d88750359de80261053ae1c6209914c152094d28fdc57f5e4f8d1",
        "c60ce8a7d775ff41be579a6ad4c23d3895d8949523af6048637d1f6ff9405781", "eb7cc38dfacfc944e8a6cfe17a66c62e1d0ba6403b061d500c40d87760044644",
        "50774cfc8e315b54e15399e7c0e925667a7f5a1627764f01c18ffcb73e54f9ed", "2ddc5b0e8f55124b9407d0714e6a66659050d91e638767a5ddedfc2924253f57",
        "07247cb77ffa57e321124d14d0b464e2e5409ee56ac3dd841ec4633a90c39014", "418a7e2407209d4d59757d5c3cdab90b7298b6281d194b3a2d66b0ecc5373500",
    ];
    static readonly string[] GeneratedFloorActorfulRestoreAttributeActiveLossFixtureHashes =
    [
        "c844469cd91f89a0b2cc0061c4df721df94c9f5d634e3931818e65ec84e5ad88", "65d6e057146bcdd95e7a079b6b5582823388e55f0fd4c89810c4d267700d43f5",
        "083d44afe92e36f223ae4810a177c1d3d454e641e64fc45027983285868cfb56", "ab717a0d96aa6512b4d712260757e0551dcece318ee49d8406f0fc38fb94c2aa",
        "5095c4ee2463640cbe1ab7ac0abf72313368405882b7a03c2d5ace28173c0a91", "36ad353049b23b795e8fc00dbd00fd103f67cac03c3af5ce218385ac3b7eef10",
        "9db969ef1e7427c26caa96b9f43537a836593925c0e8c3821b5d0be7279245ef", "6ed4b0bec7eb454e37c496ab3e884e0bdbf63dc5723f3b90f77f1b672a798622",
        "a8f2d7d07e1a47983a0d58d5b392508951d4fa33efb96d3c151889c4253271f7", "3b369cf5732757fd4935c0f06a57ef4046bcf3a40422c7b4a633564a3e5c2b2b",
        "c9fbd0e1121589dd470922f4ccce77d578cc0edb5ede708403e279dd894c4fa8", "5135b4cf78a893d890da45cc69e04a2dc7c033f186562ccdd3cbc45d1a9e92d5",
        "dda5a257e05ce64465c1cdcecb23df11c26b2898271564c07565615a5adf73e4", "c4e13bd4aea1f5474891f236edb78c6b93a51eebf3dfa480d90c3e2934d82b64",
        "df2da4e39093264e499baca9e3579757a6ff9d66d0f47fa23eed948f8af48615", "3ae421b8c72b140a2bfd3616d0164c2d08ec87209b3d8deddfa2c20a4b04d120",
        "adc18d9fa120248b14f19a2e3277bb84cb79280e8f8a667458d966561c324084", "7d0afd288be05a6f997830fbd824391a8254e4e214d3bd7c1f3037455107e49a",
        "8986bf6792fad18fd9ab4487f60f7bd30508657a4c9e423ee676ebdf75a7b060", "1ac338f3c75328b8f8cf57fbf70125fc43d37f8550c9d3602758bdde04298b63",
        "0dac5e156c5c09a7f3eb74589986d2f342c0cca497677577aea310f52d9e8dd9", "b0ef2cd6d4cf0ac20e1d3c2344361e9f0de06a62b2fca9113730cb94e01145fb",
        "fddbb728e768e388d7e9629aaf6c3b459fd21c708023e837b92c05606c7011af", "0063164b39bc59cecd9890ab5e929664500596f23d200f4e0c34e0d2323733c5",
    ];
    static readonly string[] GeneratedFloorActorfulRestoreAttributeModifier2LossFixtureHashes =
    [
        "ce1e9231f2859f4fc96784f730938e77fcdee6bf63ad5b6add0ea7f35d491e81", "6b85663e033b8f2c66492d5e21c24072b6331b5f629566d7790a424461fe361a",
        "d14adb5e205aa3027c0d3c0320ecd86062a912e9c74d4621387848a5e5b908d2", "c70cacc10c2077009a671d1b1fdb96318e9c68d0eee6a9691f77289ee354fef3",
        "0de3edc20985da1ae97ec00cec642d33a32a0a1dae468768241b68186ca2c264", "3da01934deac4288b38f1e05b8ea64a619971701779498f13a5d0382c1a4212b",
        "22f562146b604998809f4b1290759a78dcb3c15b365a23fcb55b84097dae2bf5", "a98a468ca790ebabd87327e56c8f0b52a7d8defc647333959ea5a3959bac29e8",
        "95a6ae596e41471a3bffa5ed298081566833f53a7b0640c3cdc1080dab1d11e8", "b9dd8e4b913686a1785c7ecc62eb3e9be15719c4bf81d9ae2cc273332ba8f36b",
        "098b93f361eae22079d9e0e3fb717a77cdf243aac479c2fcb3974966d467da9b", "d600091aee3752bc7061d82915aa9079ae5a66a3410c798cfd130781913bf2e5",
        "194a0b4ae29dbe3184096b97196f68471fb99dae4f35267cff3af0a8293af73a", "d7d45afb1920d6c30b8432bc56d63b2e01fc7e9e65b8547728bc9b5dc04c125a",
        "1c544f5226c8be3ebcbbe8512e28103359e36a65493d4fbaef8944ffdd0e75a3", "f296dafffdd79439485f07d1160f5e2ef26288951ba76f4e4a3998861dd33089",
        "ae6ab766d367841c799c48bbd5babdaa4de5ee8ffde192b002dfbbdac68846b2", "321292129d17702f8b360fc83c0aad8f14bbebcfd60a33093bbca1926c8156c6",
        "faf5faaaff408bdde74520204c5633733f2bedf3a77ad5fdca7bffea1ffda051", "0d8404ea0d781e44d3538bd193743478eef349967f188c39405c8934e4e418ee",
        "72fec3fda962d63a2f2763ae4d18acd257db11c42666ad6c06bfb906d038df96", "0ef1a2241f7d5c963ce62c49b22cf3e028ca308337aae19fd96a6eb511333da5",
        "267371c544a9ff34edf03400df7d82e60d731ba71d77d4c5ae8a31698be1cdba", "b0a9f272fe6fe73421e3e984251b15b1ee2fdfcfcec2e08054bf1a1a10e030b1",
    ];
    static readonly string[] GeneratedFloorActorfulRestoreAttributeCombinedLossFixtureHashes =
    [
        "bb0e441de2902fd57149f6ec8dbbbcaee80f497db8fd6a99830a85f12744c6c6", "17fb1ca483ebac0cce1d682a9e29f627654a83ae2d356db1c6b79c51e3068e61",
        "a8c0a768d1ee4668ddeeea4e950090c3179c50836081338e6638952d3b308047", "f5415cb8d5cfab7493fccbf4ec1b741621fb009aedfe17d322c4db3440f38104",
        "c620f2b3a7b15badbda41cad5363a4e21d5992628d51f048493a1d4e37894ef3", "fb7271356c07b4831cf30cf0dca964e724211aa5a4efa5c052daf2ce60b0aec6",
        "6b8046b0b3dd382fb5a9765722b97518acbedf515cafa55caf020ebfa2e10d95", "8bab3176e33aa5c5c29988e220cdac2e47eaccab3fca9d3b9cadb502d06f1abc",
        "f57202c2e55ba60d7ed58b4bb149c81b4c45073051bbdbc4eab6a83cbf1363d6", "21958f37f90bc85d4a6ce0532678f96c47866aa1a582983e2b855b2a8227e825",
        "a814b984a1633e71bba6dac7ada28f9e438118e88b7db359c6ed65fff90b8996", "4622184db43fc6446e924d5603e0af89df0d81ada61ed08745e6b47938189dc7",
        "815b6a0cb34660218e1312121486b875d63dd0f750927e85012dcb9e24ac4492", "0d1190fd1f8cca2420bf98333d6d9abfa2707cf6f4129ea6fd0262ba1a00a9f1",
        "b81f3ca54579f26a05ed4e254728980906f4256cf58bec621055ef6ec345817d", "9764dfec490d8d8b9b6f09843290c690730d58fb7853b28e833af4ff62e98b91",
        "13cda48ac75701fba0a6d6a60ba10aec5c19e66a6ff72393ac7941991e75f98a", "ba63416e6162bc24c8d4bfb8f310e49868d2a771fa5872953bdf348244a02501",
        "22f82c95039a2cc4ed46cae42418585eaa65f2f88f28b2b7fc392472795d8ba1", "c9ec19438d61fec46ea97839a735ec02195e3f76a310bc386997121afec4a0f8",
        "f61ae8b16227151d24b657689dea4b5a9c8874edb792e5d1d1df2efd55b55ea8", "8fa6d9cfd4c9a2ff44a86ca7db9f935894455157bae7d15e635b92b8c314af09",
        "1e1c0361703e1e84c9a6ed06a87c11c48ef94f8febdb47e2db56e1d38070eb5d", "2652e78a7948f5094c8ac6711296fbf918d2e63837c1318eaa2622fc08419dbb",
    ];
    static readonly string[] GeneratedFloorActorfulPoisonCureFixtureHashes =
    [
        "fafcb11cbce3ec3cfd78952e7562e51a14a1bb87d32277f03dd9f3004cad9c53", "fd4a4a496a5e9689bde8aa6569bd634dbf5af94735fae799e19e8e15101c1de2",
        "d1cc75171443531c6dc5713e639a29aa22820e6afef40df65f9fddedc4b5130b", "696db1708f69a411b9f735213813ab9c51ad5a9445a57e1db5bd653b018617b1",
        "b396655a8ec328c03eff93111661fa85ab44d3d568438e439e5d802bd96dafdd", "f27bc4eebd7fc9c94215c3f2f5dc4320ae4af680db686291f5964bf6a440eda8",
        "9fff7dc3b67de4e8e3bb0e3ff7fff98bbeaf9e1a0aae6701a73572be2b577b47", "d49f2831ded9e2e21345354a57966d5aae70dd4df058a6875dd9cbc24127ad29",
        "070a001eb0da2567f7e1283167704bfb3af98c51eb6b79ade07289e8ff7adf25", "e2eb739100adb236ab7293a5c92b7c27d6314bdd0d57529289c3cf8cdbf52e98",
        "798417c85bc63cde6f12acc2bc7c7c8d31fc375a4509a3686b22402a81b8f4e1", "6b1f6c8eab3a80de96bf1a955b10f6d8921f09f9e75e148d251224bb66d2c411"
    ];
    static readonly string[] GeneratedFloorPoisonCureFixtureHashes =
    [
        "3cbf10602a2cc67d24fc8bd71a9bb17918da294bf61eb142e4239a6535dd1ab3", "c57e74c70fb487200026a75cea57252e0a01b488fee7b614102b0dc5d8556a97",
        "1e1b660013e2433286f8f7ef82500afc34fd540cdbf13df56b848aff993b5dee", "89ba8cb3087b13b7f58af1f6bc96ca96df93725a0f20fcafe8130206afce84c6"
    ];
    static readonly string[] GeneratedFloorAttributeChangeFixtureHashes =
    [
        "fd92e1ae89185e0e30a4683c59ce06b5c7bca68f48d27ac721252f61fc68c1bd", "15a9cf610e232cf108c4cfc15e4e4379c637595e305e9ed8552833480c980100",
        "42efa7f2cd51a21ce6ae426da1d4ce604b314117b89f78e04603f5ac33e00e49", "7a5882d4ba226bca4b21c9662b4a68dfd0df0a93786b7bf52f4d48220e3f5493",
        "4051b752b4b0e37a2bf1c310adc3e4b07a81aaedefe876eeb96c8d244ef1dd0a", "1b1125af335d6ebf58c81f4d627e915878056fc1cd910af908876f31584b2190",
        "3a04137da0f82e02b32eabbc663227fbff2845f3d03e5cd0cd093a037725e9b3", "bcc049096647ea6edf8c5ac1df82f1caf566068d000c478708f15735b0863244",
        "f7c7da74d9c536df38022d8f8bb7672563fbdd0e4076429d7ce50ee237673819", "67a1fdb08af5dea9cc477fb882df6b66920c57fa75f75240336775271971f94c",
        "27f6e6a7b246949cdd4ee4035ec61e1a15b7d0c602c3591801e43e1bb8ca2888", "cc80157fbc503cae698aa38cb678b91a6e8b2c58b21534b9baca293e9f7de184",
        "46fe32dabb22fea4ae79c53658d5acfa2f80d95090d3ad3b7c452eee6742263a", "1427b2f5289565a45840ca8ca148376964ace26e995bdc83b14aacd45bba669d",
        "98361c4d935d007a8b1b754054b840b4a7cd0d8f114a8f31f899dbe971fe4cff", "57ac784e943d3bf5f3d5bcb55e735d164c46701ced5e1cee15614253ea8c853d"
    ];
    static readonly string[] GeneratedFloorRestoreAttributeFixtureHashes =
    [
        "a110ad174db64c5cdb37df6f1f8fa43dabd9033efe5aebe086cc8f7d14048ec4", "05aee8e0cf4d596634f0e2acbd2f3d524477f928103801acb8980556923de604",
        "94c7bd17de555b3104d2e7da818f5ebb22eb407d600d4a4e6b2b1d24484777d0", "095f635d9a654d1df3e807170862b43e25dabf651babcae40aecfb5cd790ce79",
        "456c888390b15ff23f4d367dccc5384b5d6a822189b90b438a8743260272a036", "2a18f855d75a0e9ee1810881d3454f7bf79d1a95f3856a7ed6646f526691d4c1",
        "0a003b221188e08bca645dd88f25de0f1faba0c89aee007538afe9826361f8ca", "8ea07ddc30e64af2bbe2b352861f4be84b6f761a1c7bb55aa46486f1eb76c6e2"
    ];
    static readonly string[] GeneratedFloorMapScrollFixtureHashes =
    [
        "77009b94afd1348a4a9fbea0e87e7d49e96415f80436ca6b71639f1b0fcf2019", "6efb3ec27e33ae77d96689f57de8c1541071e3d500332553cf640b98c6612b56",
        "a4e9697e112da4ec18d643d714cd8beb8a728b888358568fdbbd6ea6dc7a62a9", "32318250a0ff57efefb4a799cfc3fe9148a81be76a05e0714082117946d1a310",
        "7672c6fc83bdee20162b503e58ee73b76c9663e1876c3edcbd873af6c47f813e", "bfc9dedd1ae606daefeb9dda02cdb058fa1c9b0a9e0f9012be8a95474b6c554d",
        "685df35fde52168172345e059f487837e90bf00836a22d254264f44681a0aa26", "f1981738994e105863661c165c8ace6e743f4373f72ba528064b1a88d95b86e2",
        "c8e8d68d6a18c4728bfe9e172fa299c6f12636e2cf4334b2094ff585f3887951", "f62feb41020ed52bd8a7bb4970cd97d7625b10c6798b13e34f34fe07e38ffe79",
        "9ec4732ff29749ae80dc3e4655d8760ecca2206d3e838e08cac2fd3da04cf030", "3a60a9d713bde561319da49088f1c34c3c43fc02a5373250756fdfa5158d9098"
    ];
    static readonly string[] GeneratedFloorActorfulMapQuadrantFixtureHashes =
    [
        "178c693ce6be3b028252c36b9671f16e2acb028a64cde81a97168a22ba8f36c2", "3cfb48e0ce3ef17dbb2a42b74bc7dcf0e88cc949e86464419fe724d494aa7f8c",
        "8eaf318279c9fd848185d14e8d62dda65291934f34680ed6f63b9003fb77efa2", "c95f571664ae1ce31f104c3191d4cfcb6fd9cf0e97eebae8282092f1f6695df6",
        "b475b060cdb87fb5d7094070cbb55b514df30915c017612931d18c586f37a9f6", "fded262759fa00f660472cee3fd920241b82b89d0c225a372157a7811536cd04"
    ];
    static readonly string[] GeneratedFloorActorfulMapLevelFixtureHashes =
    [
        "5cc2b63535ddad3cb6ef5880dab578e9c35b5bde59e61c65a27c3e1da9405890", "3a9a8e2f6fddacd9b99d26c3b8bfd4f2177d1a2f000b4f5cca3aef46f3bd6068",
        "ffb7bc13cb9d3f85b4cb66e72457287481f1c8c1065cc55cb0be22cd352710d5", "91be796e433efab8046c89fba8a8ded1d628f703e12804de300c326743662056",
        "5865d6a1f4ffc36985f8ec4b7afa37084971722f9b97f079895f35008531fadc", "9bf4d340559a74924fdd2bc6688207148817c20919fb50bed3b71460fe8bf191"
    ];
    static readonly string[] GeneratedFloorActorfulSpellBookFixtureHashes =
    [
        "ae498d473bdec0695ee89693a370de070aff116e563a9d818c207732be64063d", "315cb621205d458e9dc153c0cfb6c5f1e73ab4b4f12413e5427d2a827e3e8338",
        "6a52e290c32f3225a13f829c969585efb0ca36a98fc311769acb45022030d265", "fb0e8af134aff207df3a028a703b50faa7bdaf25ccaf1c9ad8cba49f74345983",
        "d1f93209d2626ebc1fc0d41d1036a44b991c0ff5f6d3d758ccfade925967b2d2", "8c7c1c4a58cc296fa0d83406bd9de23eddb8e06d1d46073ec3900f8b43c4c646"
    ];
    static readonly string[] GeneratedFloorSpellBookFixtureHashes =
    [
        "544c1bf1f4bf6c35c18b4c664ac6f7d42aa54244dbe6dad68f25ce107d6ff670", "0b9d7b9ab8b003b148311b30b1acd93f148486f74952ed6ca743f762767ab59e",
        "ff96060255da74a65c9a8e405fd938575bea3c6b14e5da8fd5c221dd7079cacf", "2eb9654cd4c2e7c14be7721c600fa8cbe28510964870584eb15e2086c620010f",
        "7f14667387af44f0b225373c86647405724b0300877cf8e26e53da1b9d115fe6", "f4d19a109c0b1b5d7c3419f4cf71c714c060bd9de75ea05c2025cfe518b8b501"
    ];
    static readonly string[] GeneratedFloorObjectDetectionFixtureHashes =
    [
        "686e402a8d5a748902265d3478272b35b60d28950bde5ecdc075a1cce2da5c8e", "34c0d65316feb4990c79cdcdec353d4dc1de77df7cf9f9248574fd79938a1818",
        "ecd21f40c13d41a9a3df6f47eb2949a4cca7ccf332b9497bf44a5bddc4d9e658", "c857d08fe0402144640c5d8896b96d3c78629abe9df6765d1ced904f6d492075",
        "9eb92b2556bf194ef3c4a93c63507b42d1389f59f795556b1c7a82e4a9a9a12f", "aaff95daeda90fc5032016bcae911f9afcc4ae7761294b6af32d0d888e33881d",
        "c81d29c50b4949bd8548d31797dac2404cf610800fa07be4d191b86bc5d8a4e1", "40ff930f35887fca4f2e23bd2c7b53b4e9ab88159857c8f58afd39b9c8d72a72",
        "e59eb8a15fb74c0563a442c7acf366f341d536dfd28c0339466332bc3fccae4d", "14a1a5a54381d856925da8afb4334669b4eae3d19bad89252abc2bf390392b51",
        "f081ef4ea2477e0794204ce803f8511deba7de39d0d6d9389aa2ec0e2a5cd3b5", "f5e22e1e75e2882e912ac450548bb1333f487fd1b3145c909ed766bd671be3c6"
    ];
    const string GeneratedFloorActorfulObjectDetectionLevelThreeFixtureHash = "304c35c84402652dee670cc35279731c117a15049807465f1d9173a86d2a884a";
    const string GeneratedFloorActorfulObjectDetectionLevelThreeResultHash = "9378c35817b437e5cc7156bd3b398da308fc7d6706a216a0dfe95973671ac6f7";
    const string GeneratedFloorActorfulObjectDetectionLevelFourFixtureHash = "31eb33f71a1447a458d0a6ce73aeedb7ded5c802f101b4d8c129489d3f426130";
    const string GeneratedFloorActorfulObjectDetectionLevelFourResultHash = "4a9c4ed4fc7c7a2fd9cec1ee48fab10cf48a7b7a4edce3472d54b605af263fcb";
    const string GeneratedFloorActorfulObjectDetectionLevelFiveFixtureHash = "9f3696fb5e55319225514b9bb0c5010a2ca983d5e44c920d9c036d7589c76a28";
    const string GeneratedFloorActorfulObjectDetectionLevelFiveResultHash = "057f876408a15985b426f0ee667750e17f7187d30b768244c6f272ff10606f8d";
    const string GeneratedFloorActorfulTrapDetectionLevelThreeFixtureHash = "446a9557de1c1bed6e52a3f94fb93ea04efdce8db8d111766c0f621ebac1c5b1";
    const string GeneratedFloorActorfulTrapDetectionLevelThreeResultHash = "4742b851e6dbf1105ce64a0f04ed9ab568cae5411c9212aab7e4b112a77f3543";
    const string GeneratedFloorActorfulTrapDetectionLevelFourFixtureHash = "7d18c000c5d4e47ef4fa91c65d64eba31e42158cf831d8118f0954f13776eb45";
    const string GeneratedFloorActorfulTrapDetectionLevelFourResultHash = "cae34451b44db5e1f046d678e818ae578bc573d770a757b714ae4e225d33a37f";
    const string GeneratedFloorActorfulTrapDetectionLevelFiveFixtureHash = "c53992c76628811d78ce2d8daa407f55514046ee21a4976c1752bd464e337b12";
    const string GeneratedFloorActorfulTrapDetectionLevelFiveResultHash = "81ace5ab14a2c70f0af3d99a2a05ba7fc6a27a0a4bf940206279d81f86bdd2ad";
    const string GeneratedFloorActorfulObjectScrollLevelThreeFixtureHash = "965d6b1cb2c25e12eae00dabca76e35502c1576033632eb3ddb745ce3fcdacfa";
    const string GeneratedFloorActorfulObjectScrollLevelThreeResultHash = "c53bc390ca15b4670346fc83e66961a5ef3b74a84ad1181f970f744d6bac92da";
    const string GeneratedFloorActorfulObjectScrollLevelFourFixtureHash = "03282b58ff552b99c9e927508db33ed50580dd6a56cfb321ba459205114440d1";
    const string GeneratedFloorActorfulObjectScrollLevelFourResultHash = "e11f3f182f3435ee6c65f0a4dc711f28fecc726184e6bbb1bf2c7df07a4cf954";
    const string GeneratedFloorActorfulObjectScrollLevelFiveFixtureHash = "a40c91d21003d86b7c103761b66a282fb13ff34b4657220cb81e565e2116de0d";
    const string GeneratedFloorActorfulObjectScrollLevelFiveResultHash = "4e4c3e36a86a92bb3a9c6d8f7eb4bb4a2aed74018a922841c7f3552d93b7be03";
    const string GeneratedFloorActorfulTrapScrollLevelThreeFixtureHash = "a581d0c3073197502e772bcd1335ca660c9c74b635a2716b550c02e381be2b99";
    const string GeneratedFloorActorfulTrapScrollLevelThreeResultHash = "f80ebebd388a1bb5f1a26730bcb526de2170570f123ef3c9615cc4249f1c8917";
    const string GeneratedFloorActorfulTrapScrollLevelFourFixtureHash = "36dd828e7a53a39d75247f2d7564173ff55bb1900251e2837f9fbbff681b4c8b";
    const string GeneratedFloorActorfulTrapScrollLevelFourResultHash = "0093f01c327bd5adf6a719e264d9f5fb15969bc99be13ebc8f25514ae2318f1e";
    const string GeneratedFloorActorfulTrapScrollLevelFiveFixtureHash = "993cdb2cc5d92af0e6f1ac2b85e0613cf3526bb95524cbdecf92e13b80e998ef";
    const string GeneratedFloorActorfulTrapScrollLevelFiveResultHash = "158e544361cdc5679cd01a4a6d86537bbc95f0cc4c88052ecd9236f814423a9c";
    const string GeneratedFloorActorfulMonsterScrollLevelThreeFixtureHash = "ca7ceb6eff3f31751329fc95e20bff14ae9c983987a65ab39ae8e98f136ad42c";
    const string GeneratedFloorActorfulMonsterScrollLevelThreeResultHash = "8da81c6d1cb851128b121d7a553b0f1222c8b914287c71a7ffb700a378cb269e";
    const string GeneratedFloorActorfulMonsterScrollLevelFourFixtureHash = "c1d0fa921fb54a8f7cccfcddb55381a0cadc3c0472c1f2baafc6980595076c3a";
    const string GeneratedFloorActorfulMonsterScrollLevelFourResultHash = "de7593ed7531453f914416207d9f30a59482e9825c93aa73b62e04093fe559f2";
    const string GeneratedFloorActorfulMonsterScrollLevelFiveFixtureHash = "7d6589d1a94cc4e2ba51cec27b4ba63266dd04ef08d0e5925e1bd72682ea76cc";
    const string GeneratedFloorActorfulMonsterScrollLevelFiveResultHash = "a3c1a119c941bff2a5ba7ce11816fe3c009665ec20f1cef3f3a888dc6336b380";
    static readonly string[] GeneratedFloorActorfulResistanceFixtureHashes =
    [
        "87c6c598cc5536811acae68c0d2aa22301f64dbff4eb3bbd3082b49010f2b58a", "f351ab570b7f546c54da57b0487d294c79623d514c2f559498f768d9de4618b7",
        "500ea1d949687ac0bb9d916e473afaca9317452459eda401265f45be05ebcc86", "3a70bb7b54cc247bdff82aa0eb64ac7b0284779cdfcbcfa536c6f23dd9637c19",
        "6fcea5617ac70af41727e6b792c1efa5593886462907608e3181321cb0f1b988", "0f6b684080b9dff66abb7f4799ba4bc6f65a8725c97f44222c59f35607743266",
        "21c5dacd400d6f74b2f52e2416bc85f29c0df3d7b2cc30ec9e214e80132b88d0", "cd38a33ea4299ad2a2228dc7b94369008e1fc8b3ba41b5e341478dd0960dc617",
        "f0fc893adbb3b0b2a77e8501fec07a8ceb16334cbf02410016e61ea853a143f1", "3b8cebb69df4e922264833bb28705db497b92f2041c3d5319348491047cd8705",
        "5134ff48761a01f16d41a92811d515ac00cc451cb0ab306ee366f386f810594f", "febe29820dabc3e8f152d00d93865903ff0550f59a1c46fb04d108b00a4e7233",
        "add5cbdbab74bc0cdb56a9d162151e57a9c1778b881bae4832f018c29dc8cdc5", "a243861970813a81a7655ca4cd3b2d78c648c4e8d95e979cf01696e36aef73e5",
        "9775760d62456d04ada7a60c05a85354ca80b78114cdbdbb3f3c9e7acd13d25f", "1586ae21978d8ee6c5f9088ad09e10845043ffc7ef57f5b26e9faa9e2bfe64cd",
        "05e9bb9d8e8f9ac6aac8197540adb286d2c32b184a7663a025baac0f6ed96c83", "762b2f0044c203f9f73dba2ecfbf9bcdceac7968fb00dd406b7d646b155f4490",
        "734c96b5415b03b8cf8d54074cc570c2600745733364901c25afcf54165c9618", "514adb052d1e702e4a133e41806281f77f6facd17df04e6f6b0d109d3557a25d",
        "e531fb6b72be7e35a7269142c186aae758042145447fd348255682c4967eeb22", "ced6852021d5c6c48cad6643762b121a8034af0970977102fa72a1881ef0b0b5",
        "9dbbc9850a2aefb1916e7197683c5424d93d9126cea8ab59a752dbe605a71836", "5a599b6d7f1757f8ab5aa58837515ee5dc09dfc2fe003b28e60c029b879fdd88",
        "875c634a1f407ca9fe490586f529cbc80433a0fa43cefb9ce049fa2efa8a3ba1", "df1bfb3af43afa277da86b87c77d4e4463a77f276ce8496d879fc7212c2e175e",
        "da9b114507ccd5bdcf63d1bc9f14c321364874a8dbad27c7f24afa983ffee36b", "0360d34ed8e9cf8bf65d6d1f202969b7385f038af49e03726361eb26dff73570",
        "33ef2312c95db2ed28fb73edaf071e8cc396e35722360d2e78a3be7e81cba0c8", "e6ba22db4c1aaeec369aa5144340355dff831930986be4c9ba43c042c2812afa"
    ];
    static readonly string[] GeneratedFloorActorfulResistanceRepeatFixtureHashes =
    [
        "7b92a6b3434f4e36f9aba369c0ba9d0136f363e413073895f49987a7c918878c", "3d68e25c92a77707879544f52997a161824e2fb66eb2911954a71360f34f1344",
        "36d3242969f1270891e968d0021ed97a59c004a7165fe249fc756077b3b8791d", "db1ae1cc4ffdc4b3687f5c3bc0b447bd88d7872a47e1e25f8972e2dbda3a96b0",
        "e0a2d96e7a6115c71d6e69d1bcdeebcf76c1a59ac30619d53199511f7461faff", "83cd3feb81ed2aa3bbec2a6d7631995af5a92393d645673479e9d0d9834ad56d",
        "146a42dc47d701c8e98350048d45bb95bff085b866e938052195249ec2ac9b01", "469cd5526f8712d10d60d409b824f99abafa7c611ae8597a24266f1773ac4425",
        "c91b6407f4d702347ccc0cd244e8f5d48d5601fefd1438f8b9516c6a7155aee5", "3e19faf26f7e8c07095e730161515c6a17d08dec6b654ce8d8757e4dc650fc3b",
        "c8107ce0cef6d24d26616424010890247df351180caae88db736bbd68f9d5550", "b97db4ce629fded5b25d8b89ec196764743de3a15c68b69136d35e5d6bdc99bb",
        "cabe122ad825af4e520e527ebfdffd64bb324bd5ad9e1740d62151cd79f41414", "2679d4dd87c127b00ca6fa9ee5d13220c08d9a858ce198e1584f9c0c75178688",
        "3fa2e5014bfa9c73b88680c3e9a4455b0c83899f4b2a3e242dd82e0d62253a90", "24ed61086d6cee60db25fb688e6959d16ce7675d40871e179d5a7a0e1a839dcb",
        "442f0d61fcb1e2e68ee03e85a03199e2aa5b811b3f446e3cc0e0e58343279221", "e019fdeb7fd73be176783fe2e1330054aacad9ab027df52acd3325faece12edc",
        "3bd87874e94c7598ba759bbaf15d124e5b3743c79e159788f8705da995abef4c", "6fb342ace1c0929fe295b864c91d10ed953d184a9fd001163bbc931ba113f7fb",
        "39f5c79005b3b5a91e05fa243198cf2e701f795323080fe196a659bef12b4ee5", "78ef7f5fb6a407b05bb3a5982e9e384f1a2d3141ac75a2abeb1718e17c8b4c77",
        "e9600ea96b0390831d6333b70989c7527d3288eb36c720fbb79aee7899185acb", "3b889bdcb52e75753269706249dfd867e3a56f9e0c3ee83dc6bd7afb5eb41781",
        "0fd85d9e8eb9b9799a7def342eabf517a4be712d9ba7e976fd1c5bbec9a7c70b", "3bd6e5ae770b7864c02b172f8182cb6a57d4aefc37c212a4b8e280034723cd95",
        "2d037a9a8ed467e74b9de6abac33dc711964aabeb68a92bc6f01aaab724532b8", "193427f3b250bf03d1c77a843d230c909e2e60a3f64085ea9544ddfa33b2ee05",
        "1c46a194c574d4853b649f1d0bdddb80a913902e582c7aa99750f8776fb2017a", "d77af65fc3b94b6b0f760cff877130ad4f2ed95156a89f1a163d66c071083ca2"
    ];
    static readonly string[] GeneratedFloorTrapDetectionFixtureHashes =
    [
        "23f3f8e4c8088f5d6da26147745e47254b3d7e5c4cbbbcc7c2838ebae50778e3", "abb43090da7eafb94cb4b98b9f2b3523f840c702958585aa3d3cc8d9d2184e46",
        "5b4c222e7b495e7479f64be642b38d739706f8bbca2261ada2f0a5aa099994d5", "aaf8526f543db717e0b31935f333de14d1ecd7c224fd2af71e187a84b6c119df",
        "a293c1c66bf9f8a2b6e322781f730b5ef35edf7358bc87a4d31936ebf19e905b", "78ba21a4543462b08241bf5e70eafc754e27685de4cc7d739be263cc7305d2a3",
        "0b92c45ba8663ef0f673fdc9787c3abb1aab09b842cd201ad97d187f686ec368", "1498700ca6ee694c03216db076e45c67c246e0654f7a5baec42a7b2674368b09",
        "31447cf45c7b49671e4a17fc056d296ff2f7f0768544dc5dca54dc9f71311363", "8ce2fe3e6a5cb0405ee2bc5ff4ca700c52bcc7d3b46d117a50b5b7325637912a",
        "baf5d24df23ea17459fe64334acfbe5e60fb7392259701c8d0729113b8cd6ae3", "409183c306bcdc485bd09bf70b35e5b0112feec8518fca483e50f1764db91d05"
    ];
    static readonly string[] GeneratedFloorMonsterDetectionFixtureHashes =
    [
        "ee572eb13734763cb51d38d1c84817f524c4a705b4b0985ab36b1babcc175818", "fda32439d3985ab605e4b31bfebb8768c0c8878f7d6cc662438520d2390c8b3c",
        "9cbb26e1f7db3019fe6a7a816bead797c090d561aa8b292d472be57353e609da", "c96fc4c018d706f73fb3a8d7e6fa0138da620035f49aee0c4e0c5153870fa11d",
        "29fa908751dc97329e24b3c6427fd47c2d86028787045bd19ecb746ce2a1e341", "cfc836007e61b9554914eb2a97f8c703192a06cc1e92a42202e63d41ecce7078",
        "efbd3ad8cd0a7f3fef469e68e53d7ddf51df85c7167d8e1083b3900b38ba8d2b", "4c6e0e7422d52884d9af2868848497dfd19bf973ecd2722a77da9be3f5e974f0",
        "be68657842c5894e47961c79f4e1f60d99ec4f6899ac9b3bc8bd9e80b7f5f475", "dd15db2293c3e88cfe8a9864976c068fe6361f4d9e3f25391d2318f66208cc3a",
        "e24601bcf3cb474d7a500b36ab307de363cec5004ed80c433d0f3af8ad74c7de", "8fb48f55f7d89dec385b7ce90d372e3580ecc6643260b8d9a9c67caf904e5c1d"
    ];
    static readonly string[] GeneratedFloorLevitationFixtureHashes =
    [
        "83e661c3df8e49df4e971228a933b6cfc0c7a4f430bdd72e48cd0cfcfdf02cb4", "1ba02b0e34ee00ee71d18a7c2d2dd0c1027beab6a8d2e9a0a03bc098af203568",
        "1e6bedd5822f96a1b568c755ba9f115386e56ac93aeb7d3ce8fcf9629ba625ce", "205bbb8516922f24c868966bf215303363cf59a0422866b58df7645e23b5876a",
        "05143915703ff4969ba7bba4d9bc4d2f9c7051edfb580d78e91211f43a94dd73", "e225fbe40c513ef9472613c14d2047f048da5a92e252fe8164f6ebdda7f48912",
        "235d0aac9839e901e4fcf89083eec817fdf47ea567517efc473bdc813cc37c30", "804827fedf007b7d1385a550c2d7b88455a310107f677f5c50021c45d0b306e3",
        "d5108b13d73d06a6dcb2ac0fe22de2cb44a035b64fd94237381249905a50403d", "ecd90edbea6bbec82ee2abedf4ee520c632e2d76946266ac2578b5a3afd79c7d",
        "c8499c58c0bf9fc2d71ef74590ede1099168a7fb28722b70ade59a2ac7c6e0f8", "30afcf19efbb59383d7c8a6969c54c82a08f06ba2d48a573c5eee773280e8ece",
    ];
    static readonly string[] GeneratedFloorActorfulLevitationRepeatFixtureHashes =
    [
        "028ab3a4d402f37e6e613d25eaf6abd1dcca84739090aa8959727c18191f5b14", "65ef59da7261d0b989640f05086b2a0499d82df28691cf57aa623053232add82",
        "d64ecad635c940fba6a881f20892852a14968df0a5ff4bad29f8f56a55daed81", "abaefae4a02d8b0c3387c529b447a74db7d0f8b008f9e4abbac9fc78c0089730",
        "5978d3bf2cfa5e69170d699342c099b44d62bf01519999ddd6ef649eddf0ee53", "e01773d32f4c034847094ebc4c3ffea98a1ce8b2ac2da9cb32cf16acf348356c",
    ];
    static readonly string[] GeneratedFloorActorfulLevitationScrollFixtureHashes =
    [
        "904ce6ef5e942360f6fd0c60c2c1305845ece5840de7dac81a94c24878a1c2a1", "0fb7a7d504f3311bbe4d055fbe0a1cda48ace32906a3ea086adb10d1659ef86b",
        "d1a66d65410828e8c6ece7dae78885d25044318106788d19bf4a0702f2ddfdef", "6c60f5b78b45672f43bcb5a29e85d8d61c73fecfb12dac67bc3e877de77e5c74",
        "300c7d2c7cd9c0cea23d12d1d036b8b4caeacbb16a984d1074518a4c7cad74cd", "1898f207619149366e824de866a06dfcc0b4c848fbded289ee281e2d7638a024",
    ];
    static readonly string[] GeneratedFloorBlindnessFixtureHashes =
    [
        "03193ee8ccd220f3a72d712299cc4c061434ae229160b8029a463fe6c10ab235", "b53fadd2368d75b05df9836fe04913ffc4ce63971393d38506e1676d721e8555",
        "ed7719d4937b4cda0b35565a07baf29ca249dac5a021118a1ad2c787f11a48aa", "b5f751cb92d4fb65341315f93fb3e6e3dbb4a1b2714092243abe80d5e081a9e4",
        "a4dc8a9fc84eca6cdf892425293bb224f953fbe70579ba34e105914c5944b114", "0e7df5d1484d92b53150a3d7524d60a6e1fc54fbe5aa8a6d5049f5692c1ad2c7",
    ];
    static readonly string[] GeneratedFloorTrueSightFixtureHashes =
    [
        "b2c2eab1174ead38603c9ee5eb22d910be446d3a2ecc836619fc4b1debc1078f", "7ed9a6361e1c2194f7889a7cf27b7222e6631fd5bb33a702517243c977843d7d",
        "8ad40be0ea5899376d178d3c2d5d611bc553a102823d3ff0c9bed33fc9b67990", "4b3732969b4ceae1c74888371e12d6cd73f6d7c57284bac0112334e48208932e",
        "2db884f94009adb699f6bed171204279d7ae06c73cda69a9b8a5d3a154148731", "1f0633cb047270c46105dc856542f0c8c31b40f9951109b07794e7aee7dce137",
    ];
    static readonly string[] GeneratedFloorInvisibilityFixtureHashes =
    [
        "deaefeb196c0616b2ec74a3bb7b1c28568b639fe8818e3b3c837128693071647", "b4f0fd543af07fd12444f6711cb2be30d4a2c6aabc3c63103c5d1585572f598b",
        "bc121a0368d92213a85de6dccff7b3abf52f1bcd046f1a7a55d211267bf27782", "a83b2d0245d0752764b7287aa0bc68afa0074361f72ce3da5d2f6798f9d2fcb4",
        "ab9dcf8659da4e704dea09d282148e2abf10affbd7082189c3ddf28d5362830b", "fe26184100ba529837090221b1e9f6ae9e5d2eaa27a4ec648e91cc3ccb16b422",
    ];
    static readonly string[] GeneratedFloorActorfulInvisibilityFixtureHashes =
    [
        "b0c922819458aabdf8e5078fb0fc0f104c9ff16287aea8c768e577e4de342683", "cc44e801fcde15ab0cb8c9c25391d9dd060f7b5f36a7df6b7ca2b3875df2e5c7",
        "f106b55534d0e40355eefd052b630394dca31589c038e7de4c0c3e39306f910e", "e472836254d25d9101fc4a19f0d73d34c985c3aa9ac957a8b629f314bf1f8441",
        "77296e9e6152828e6deef2a4ff83b1a376f835d4a3b09b75bc8bd7c0fe1dab10", "e972f6e62ffea6b23dd2fef2a3bae94da8c03bf3071d76813438fa3b99d87ee8",
    ];
    static readonly string[] GeneratedFloorActorfulInvisibilityRepeatFixtureHashes =
    [
        "a190da0ce80f601489540aaf6956b716c8d0b6945812000b0bfb914425f44a8f", "21a6971f021582d61dae2815ab78be962e0b629c7cf64c81bec8be6ed006c6b7",
        "b6912757b4510025172cdeefb603846b9d2d9e505e45471c1cfcf2a0554dd15e", "ceec238a1265167188610439b1e6d8f60dfe69e8ff94f1f646c0685cd2c2ab25",
        "ee9812ff53d620b5854530bab979e0eda2501673e0ec39db2e762c333dd96b24", "45c6988af22da82689134852e31ec220d9a0111054ffdd2bbfaf2c068545acde",
    ];
    static readonly string[] GeneratedFloorActorfulSpeedFixtureHashes =
    [
        "f1053eb5caf717d531f0b4dea3fe8fdbc6d261c3a2626b44640dd259f64ed413", "e8f8cf1eb0899194f5278c66977d15cec6861e17e332202cfec9dfb1d61a9b3e",
        "baf07470b01f9f5ad872768a005ddb28ba54e896fe50754adcaccb4a073756d6", "6d92c707dfcfc84128658a56a68c7ae558dbf399d9f0150362df4bdfb7392e94",
        "390a77b1fe3c132961c6dae2ff780239b52e4f8b932c45b166afb0c79f2f530f", "233ba2d433460199aeaf7228fa896749410007a6fd59056f6d685e7da36f49af",
    ];
    static readonly string[] GeneratedFloorActorfulSpeedRepeatFixtureHashes =
    [
        "3aa8be923e7c56b2825142c799b968771d84723bd7f82e4b0df704b0b8c381cf", "6cdc6b8624d2c579c3f2ebb3cb5898535045a21566ce5560e4ee9639d29d845e",
        "e9a55dfe76391d9472710691c44ea18227dad007925a26dbdddfc4be551ccc36", "2f70a3c44bc09adb994741bf24b117d1efc205efb7d9deb20d70f4ad51c7271c",
        "4cb65b4fa0f79be27bcfb246cb7fe3bb3e4273c740c40242d31283459322ce1d", "940d9d5f0352ba3806ce081ff402b02aa4e043dad5943bed9d2b0d8fba3fca4f",
    ];
    static readonly string[] GeneratedFloorActorfulSpeedRepeatTwiceFixtureHashes =
    [
        "2645ed9c55455f857eb6d2bef9596244f7f948126057bfcbd0920195355a4c80", "0cc1d79a1e439b0216ede520e9c39c733f61db01b45171ad50fdbb1930292f2c",
        "5aba798adf3d2691df9c84ed8c7ddb890cd69d3d32b9b1c26e01b791de9c463a", "19881c9e295f4294f735dd4cb26cb67fef741e6b66ed89fc76abbc6dd3b375a3",
        "76572cf8a838e4891dc8b7d0fea43c6915caa9a5ed1b30265ada71b0ae8553d5", "1fb5b30584c1ea3013d1107f98682b573c1b0ef9190c14b1a1da4bc3729add08",
    ];
    static readonly string[] GeneratedFloorActorfulTrueSightFixtureHashes =
    [
        "8dd8bd41e857c6d6c215286b41acaacc1bdefe618692a01ec196fbcb5a89440e", "1ba2dcffcdf6082c39dea6428009a8b4d8b3918daecc31699c5d8e06ca799809",
        "36d6dee15ddc20cb3ff39788a142d6e6875386ef5feb2be092a2e3405a019d7c", "7418f6c344cde17d281227d17d5eef07b00f596ec5600fbd48676f4b85c73cb9",
        "a81b8ca9ae0fb0725fc9b97c2e0b945a3fb9f26c0e47c0045caf96341fd837c7", "862679efeb06a85dfce227c2e08663848824949c2dc9fe02254100c86dd7a504",
    ];
    static readonly string[] GeneratedFloorActorfulBlindnessFixtureHashes =
    [
        "aef0f37889bf716c340f57003b4e07cad461cef5a511c8705b4b076f5b9b14bc", "fe095f506035a2552596b973c49ae432938109e5e4be0dac3d4ca368ea0ee12c",
        "5a7861e8bd5aaa2163c9c4d697d275f73b33f6a3cc4425fdac7f02d238cf78a3", "35ee85e37a28b6a6f0a9d39d259bb276663a5fa355d066ea5a4529e04099a9a6",
        "2228b4e24817d6d067be114a5af2d07136915c1a2269cf689038eb471cdf55e7", "4a05229b2029c129f906522254a06931265025b129c2831f573169094276e7d6",
    ];
    static readonly string[] GeneratedFloorActorfulBlindnessRepeatFixtureHashes =
    [
        "f3bad6aa6ea857c1d40c920fd78354efb91e4dbb96d7021631d2fff7b7bad59f", "1eacfca162f487c29dac993bee0713979f852dbf34687968221a93798785bccf",
        "ad7a3827a9c90698b64b6b3031161fecbc2422cc1d7cc323cd1acb68d59a45a3", "5d9fc12b4eb0d9e5aba8a1c71096d6b4b9254156ac014c167e5d9e4079bf337f",
        "68fe412f27ab10db13493dc4021cce09a9208a2633c5892b51f95018ac3f9b49", "135633cc2524075221b097b5df0b3cd6a6f521d9c0e63a524a1e6a5dca35e6e1",
    ];
    static readonly string[] GeneratedFloorActorfulTrueSightRepeatFixtureHashes =
    [
        "740711bfff39578b1a1461537303fa6f78f984f23f0213720faaa8e499cb72a1", "2466a3032cab1f5a15efcd6dfbd3f8a35141d086af43ffccf277a5197e7c0b6f",
        "99008dc24890f2538225242b89ab861f36f6ee96f12a2267eb37f2af7e861af3", "631c92e5c3b5115b0a2d069801b6b725c1899c4c90ebf2c0a6f725d8c54642ae",
        "3a65fc1175e4de495e2a969dff001e773a7b1a5999e1a9f2f6ed8169684441cc", "44ce6eb4aab189aa998c76f493cb0ee4bfff9e0d3f2c54094da6425471525976",
    ];
    const string GeneratedFloorResistFireFixtureHash = "101dde3692f408e12a5a5bdf92b484498d996c74c66d2c30f5a8325c9513768a";
    const string GeneratedFloorResistFireResultHash = "c89b1ec8a6a395a7872cafa3fa79e04985321bb9c5d594939f13fc7e8e9c8eef";
    static readonly string[] GeneratedFloorResistanceFixtureHashes =
    [
        "78744bb4b6838dfc3558a298242d18a03b8636888888aac9444250292f9509eb", "8787ee86ae4bcfe6c776f97ce4a3132da15179780c8be44b86a0cf5794685976",
        "c37ac12166867505dca9e39ce7aaea21bddc4a0b749cfb4f488d87a7db45d117", "677ca6530c1fed0220d2a0b1b141eedb0dfd79876aa453f59df26b358b0d20eb",
        "9dcc1461e51d2b919b4e7fe54cfce6cf999f84ebdaae096d68943f902f8dd80f", "79e0000748200c4f390de337995b76238fedfe7e35c215af0570538b21b5fe43",
        "b1d2bcad8b737befe95de324f955f230b9a221cd0288d2e309d82c846e76e9c4", "0778106e020ef2fd5fe38191708d431daf3601b194288f3d92a8cdc1cbbf978c"
    ];
    static readonly string[] GeneratedFloorResistanceStackFixtureHashes =
    [
        "ee478ef14d78f0654e6e7be3e0fa71f60fbdba4135edda80aa895112f208ee3a", "e6a3680438433a6567d1e6e24086ff57ec10c06ef0b4942e0c966e71849f56f0",
        "a5c36861f5ee1ad59766d23c68d518389700ffbe57078b838cc2fadec146bd74", "15caa1ff232aa97c13193ad8a17e9a3f74d643745e7e34d98876476adcfbc1a4",
        "8c13e3f02d91a27e3056a65506766ae6a8c1ea47122bc37cda5faa9222a364f5", "0b0db6255750479fcd1e40f5fd0c47b7b6771c4eb3d2f60e54c1789fe716ecad",
        "4942148377231c2ef871403a7f0bf4d93454f0218ea912520b81eaf8adec7f3c", "d19413bee35ac35629f67b25fad85df21b1bd7e9bfa0a04c2db7daa3a2024209",
        "f437f0066efc2fa46b9e4f47e6c156709bb85e260ba931a754290b641efe7036", "81eb4c37e0de29c3ef98d6e8e2a72b6026317e370067c361306b19be189cc258"
    ];
    static readonly string[] GeneratedFloorResistanceThirdUseFixtureHashes =
    [
        "aebf6bed1159fae1467d432684423d8a278fd7b44613813a747459bb764f28dd", "c3d69090395126b96f5776e9e9215eada0ad840bc54072aef405f57a478ee86c",
        "50093e05875738202f545de6ca957be5654014ede26498e6bb6b8cd10f037930", "19526dd5f1e1c4af6b47efa52f9a2e06f647e99876ee8f1b7c4bda11feaafe36",
        "5c23e766cf233c26893feadf290d29994e2e7b20d9b6245a357189c708b96fe8", "2b853bcc47f8cb8f8075fa8e4269bd150420f9cf3cfe17f1fc4df351b4c62fb0",
        "d3ea5d240aa63e717a3754ad5995d437fe0abeaea953853477d84a9faed53ff5", "75accf4629967d330429da142b4ab5f57798f9d0c68a178d3ef116114953f0b4",
        "955b9f697ee34fe2773b4652ddabca3d1e798513890f29dcb824ddc7019cb706", "449159a72851b070cef928b1db11c3ddcf414f8bcfd40badf4859a95e72b2118"
    ];
    // Integration coverage, separate from the captured native comparisons below.
    static void CheckCarriedEffects(NeImage image, string path)
    {
        using var input = File.OpenRead(path);
        using var gzip = new GZipStream(input, CompressionMode.Decompress);
        using var buffer = new MemoryStream();
        gzip.CopyTo(buffer);
        byte[] save = buffer.ToArray(), definitions = image.Data(image.Segments[11]);
        byte[] prices = image.Data(image.Segments[27]), weights = image.Data(image.Segments[12]);
        uint seed = 7;
        int tested = 0;
        foreach (var (kind, last) in new[] { (1, 42), (2, 38), (3, 19), (4, 6) })
        for (ushort subtype = 1; subtype <= last; subtype++)
        {
            var world = EpisodeTwoStartSession.Load(image, save).World;
            byte[] data = world.Player.Data;
            // Give the hero time to finish the action and start with a free monster timer.
            ItemStore.Put(data, 0x4e02, 60);
            ItemStore.Put(data, 0x4e04, 80);
            Array.Clear(data, 0x4ee6, 10);
            ItemStore.Put(data, 0x425a, 0);
            var items = new ItemStore(world, image);
            ushort belt = EpisodeTwoRandomItemFactoryRules.CreateKindFifteen(64, 6, 3, definitions, prices, weights,
                ref seed, items.Allocate, (parent, slot, child) => items.Insert(parent, slot, child), items.Free);
            Require(items.InsertPlayer(4, belt), "Cannot equip test belt.");
            byte[] record = kind switch
            {
                1 => EpisodeTwoRandomItemFactoryRules.CreateKindOne(64, 6, subtype, definitions, ref seed),
                2 => EpisodeTwoRandomItemFactoryRules.CreateKindTwo(64, 6, subtype, definitions, data, ref seed),
                3 => EpisodeTwoRandomItemFactoryRules.CreateKindThree(64, 6, subtype, definitions, ref seed),
                _ => EpisodeTwoRandomItemFactoryRules.CreateKindFour(64, 6, subtype, definitions, ref seed)
            };
            record[9] |= 1;
            ushort handle = items.Allocate(record), pack = items.PlayerSlot(13);
            ushort target = items.Contents(pack).First(h => h != 0);
            if (kind == 2 && subtype == 32) items.Record(target)[9] = 5;
            bool belted = items.Insert(belt, 3, handle);
            Require(belted || items.Append(pack, handle), "Cannot carry test item.");
            var game = new EpisodeTwoStartSession(image, world with { Player = world.Player with { Items = items.Records } }, false, false);
            var view = game.ResolveTurn();
            var before = view.State;
            var goblin = view.Actors.First(a => a.Name == "Goblin" && a.X == 52 && a.Y == 3);
            string label = $"C2 item {kind}/{subtype}";
            Require(belted ? before.UseMenu!.Any(u => u.Handle == handle && u.Enabled)
                : before.Bag.Any(i => i.Handle == handle && i.CanUse), label + " not offered.");
            var result = game.Use(handle, game.ItemTargetSpell(handle) == 0 ? null : target);
            if (result.State.LevelUpChoices is { Length: > 0 } options) game.ChooseLevelUpSpell(options[0].Index);
            if (result.State.Targeting == "clairvoyance") game.CompleteClairvoyanceTarget(before.X + 1, before.Y);
            else if (result.State.Targeting != null) game.CompleteSpellTarget(goblin.X, goblin.Y);
            var after = game.ResolveTurn();
            Require(after.State.Clock > before.Clock, label + " did not advance time.");
            if (kind == 2 && subtype == 20)
                Require(after.State.Mana == before.Mana && after.Actors.All(a => a.Handle != goblin.Handle),
                    "Fire Bolt scroll should kill this Goblin without using mana.");
            if (kind == 1 && subtype == 42) Require(after.State.Level == before.Level + 1, "Draught did not grant a level.");
            if (kind < 3) Require(after.Belt[3] == null && after.State.Bag.All(i => i.Handle != handle), label + " not consumed.");
            else Require(game.World.Player.Items[handle][14] == record[14] - 4, label + " did not spend one charge.");
            tested++;
        }
        Console.WriteLine($"PASS C2 quick use across {tested} generated potion, scroll, book, wand and staff variants.");
    }

    public static void Run(NeImage[] games)
    {
        NeImage image = games[1]; Require(image.Sha256 == SourceHash, "C2 item-use fixture belongs to a different executable.");
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-item-use-oracle.json.gz"));
        CheckCarriedEffects(image, Path.Combine(Path.GetDirectoryName(path)!, "../../analysis/fixtures/shade-north6.sav.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash && root.GetProperty("resultSha256").GetString() == ResultHash &&
                root.GetProperty("traces").GetArrayLength() == 52,
            "C2 item-use fixture identity changed.");
        CheckClairvoyanceTargetFixture(image, root);
        CheckGeneratedTeleportScrollUseFixture(image);
        CheckRestoreAttributeFixture(image);
        CheckStatChangePotionFixture(image);
        CheckSpellCastFixture(image);
        CheckLightSpellFixture(image);
        CheckClairvoyanceSpellFixture(image);
        CheckMagicArrowSpellFixture(image);
        CheckProjectileBoltSpellFixture(image, "episode-2-cold-bolt-spell-oracle.json.gz", ColdBoltSpellResultHash, 7, 3, 2, 8, "Cold Bolt", "cold-bolt");
        CheckProjectileBoltSpellFixture(image, "episode-2-fire-bolt-spell-oracle.json.gz", FireBoltSpellResultHash, 15, 4, 1, 12, "Fire Bolt", "fire-bolt");
        CheckProjectileBoltSpellFixture(image, "episode-2-lightning-bolt-spell-oracle.json.gz", LightningBoltSpellResultHash, 16, 4, 4, 10, "Lightning Bolt", "lightning-bolt");
        CheckProjectileBoltSpellFixture(image, "episode-2-cold-ball-spell-oracle.json.gz", ColdBallSpellResultHash, 13, 6, 2, 16, "Cold Ball", "cold-ball");
        CheckProjectileBoltSpellFixture(image, "episode-2-sleep-monster-spell-oracle.json.gz", SleepMonsterSpellResultHash, 23, 6, 0, 0, "Sleep Monster", "sleep-monster");
        CheckProjectileBoltSpellFixture(image, "episode-2-slow-monster-spell-oracle.json.gz", SlowMonsterSpellResultHash, 24, 6, 0, 0, "Slow Monster", "slow-monster");
        CheckProjectileBoltSpellFixture(image, "episode-2-fireball-spell-oracle.json.gz", FireballSpellResultHash, 28, 7, 1, 20, "Fireball", "fireball");
        CheckProjectileBoltSpellFixture(image, "episode-2-ball-lightning-spell-oracle.json.gz", BallLightningSpellResultHash, 29, 6, 4, 18, "Ball Lightning", "ball-lightning");
        CheckProjectileBoltSpellFixture(image, "episode-2-haste-monster-spell-oracle.json.gz", HasteMonsterSpellResultHash, 33, 9, 0, 0, "Haste Monster", "haste-monster");
        CheckProjectileBoltSpellFixture(image, "episode-2-teleport-away-spell-oracle.json.gz", TeleportAwaySpellResultHash, 34, 9, 0, 0, "Teleport Away", "teleport-away");
        CheckCloneMonsterSpellFixture(image);
        CheckCreateTrapsSpellFixture(image);
        CheckTransmogrifyMonsterSpellFixture(image);
        CheckSpellOverdrawFixture(image);
        CheckLevitationSpellCastFixture(image);
        CheckHealMediumSpellCastFixture(image);
        CheckHealMajorSpellCastFixture(image);
        CheckIdentifySpellCastFixture(image);
        CheckHealingSpellCastFixture(image);
        CheckRemoveCurseSpellCastFixture(image);
        CheckHealingSpellCastFixture(image);
        CheckPhaseDoorSpellCastFixture(image);
        CheckTeleportSpellCastFixture(image);
        CheckNeutralizePoisonSpellCastFixture(image);
        CheckDetectTrapsSpellCastFixture(image);
        CheckDetectObjectsSpellCastFixture(image);
        CheckDetectMonstersSpellCastFixture(image);
        CheckShieldSpellCastFixture(image);
        CheckResistanceSpellCastFixture(image);
        CheckRuneOfReturnSpellCastFixture(image);
        foreach ((string traceName, string message) in new[]
                 {
                     ("levitationExpiry", EpisodeTwoItemUseRules.LevitationExpiredMessage),
                     ("detectMonstersExpiry", EpisodeTwoItemUseRules.DetectMonstersExpiredMessage)
                 })
        {
            JsonElement expiry = root.GetProperty(traceName), expirySetup = expiry.GetProperty("setup");
            Require(expiry.GetProperty("nativeReturn").GetInt32() == 1 && expiry.GetProperty("statusCalls")[0][1].GetString() == message,
                $"C2 native {traceName} day-rollover callback changed.");
            foreach (string key in new[] { "calendarSlice", "timerSlice", "dispatcherSlice", "effectSlice", "counterSlice" })
            {
                JsonElement slice = expirySetup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 {traceName} {key} instruction slice changed.");
            }
            byte[] expiryData = Convert.FromHexString(expiry.GetProperty("before").GetProperty("dataSegment").GetString()!);
            string? expiryMessage = null;
            EpisodeTwoPlayerMovementRules.AdvanceCalendar(expiryData, 1, allowKnownDayEffectTick: true,
                dayEffectExpired: messageText => expiryMessage = messageText);
            byte[] expectedExpiryData = Convert.FromHexString(expiry.GetProperty("after").GetProperty("dataSegment").GetString()!);
            Require(expiryData.AsSpan(0, 0x5000).SequenceEqual(expectedExpiryData.AsSpan(0, 0x5000)) && expiryMessage == message,
                $"C2 {traceName} counter, timer or calendar differs from native.");
        }

        JsonElement trace = root.GetProperty("traces")[0], setup = trace.GetProperty("setup");
        Require(trace.GetProperty("name").GetString() == "generated-detect-monsters-potion" &&
                trace.GetProperty("nativeReturn").GetInt32() == 1 &&
                trace.GetProperty("statusCalls")[0][1].GetString() == "You sense monsters",
            "C2 native Detect Monsters potion result changed.");
        foreach (string key in new[] { "factorySlice", "useSlice", "effectSlice", "queueSlice" })
        {
            JsonElement slice = setup.GetProperty(key);
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 native item-use {key} instruction slice changed.");
        }

        RecoveredEpisodeTwoStartWorld world = RestoreWorld(trace.GetProperty("before"));
        byte[] beforeData = world.Player.Data.ToArray();
        ushort handle = setup.GetProperty("itemHandle").GetUInt16();
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        Require(session.Snapshot().Bag.Any(item => item.Handle == handle && item.Name == "A Potion" && item.CanUse),
            "C2 captured Detect Monsters potion is not exposed as a usable unknown potion.");
        EpisodeTwoItemUseResult result = session.Use(handle);
        world = session.World;
        byte[] expectedData = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
        Require(result.Message == "You sense monsters" && result.State.Bag.All(item => item.Handle != handle) &&
                world.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedData.AsSpan(0x0CF2, 0x3000)) &&
                world.Player.Data.AsSpan(0x3D0A, 4).SequenceEqual(expectedData.AsSpan(0x3D0A, 4)) &&
                world.Player.Data[0x3D7C] == expectedData[0x3D7C] &&
                world.Player.Data.AsSpan(0x4A48, 2).SequenceEqual(expectedData.AsSpan(0x4A48, 2)) &&
                world.Player.Data.AsSpan(0x4D5C, 3).SequenceEqual(expectedData.AsSpan(0x4D5C, 3)) &&
                world.Player.Data.AsSpan(0x4F1E, 10).SequenceEqual(expectedData.AsSpan(0x4F1E, 10)),
            "C2 managed Detect Monsters potion message, inventory or globals differ from native.");
        CompareRecords(new ItemStore(world, image).Records, trace.GetProperty("after").GetProperty("allocations"));

        JsonElement noEffect = root.GetProperty("traces")[2], noEffectSetup = noEffect.GetProperty("setup");
        Require(noEffect.GetProperty("name").GetString() == "heal-minor-potion-no-effect" &&
                noEffect.GetProperty("nativeReturn").GetInt32() == 0 &&
                noEffect.GetProperty("statusCalls")[0][1].GetString() == "Nothing happens...",
            "C2 native no-effect potion result changed.");
        foreach (string key in new[] { "useSlice", "queueSlice" })
        {
            JsonElement slice = noEffectSetup.GetProperty(key);
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 native no-effect item-use {key} instruction slice changed.");
        }
        world = RestoreWorld(noEffect.GetProperty("before"));
        handle = noEffectSetup.GetProperty("itemHandle").GetUInt16();
        var noEffectSession = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        Require(noEffectSession.Snapshot().Bag.Any(item => item.Handle == handle && item.Name == "Elixir of Heal Minor Wounds" && item.CanUse),
            "C2 captured no-effect potion is not exposed in the level-two bag.");
        EpisodeTwoItemUseResult noEffectResult = noEffectSession.Use(handle);
        world = noEffectSession.World;
        expectedData = Convert.FromHexString(noEffect.GetProperty("after").GetProperty("dataSegment").GetString()!);
        Require(noEffectResult.Message == "Nothing happens..." && noEffectResult.State.Bag.Any(item => item.Handle == handle) &&
                world.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedData.AsSpan(0x0CF2, 0x3000)) &&
                world.Player.Data.AsSpan(0x3D0A, 4).SequenceEqual(expectedData.AsSpan(0x3D0A, 4)) &&
                world.Player.Data.AsSpan(0x4D5C, 3).SequenceEqual(expectedData.AsSpan(0x4D5C, 3)) &&
                world.Player.Data.AsSpan(0x4FCA, 4).SequenceEqual(expectedData.AsSpan(0x4FCA, 4)),
            "C2 managed no-effect potion message, retention, clock, calendar or RNG differs from native.");
        CompareRecords(new ItemStore(world, image).Records, noEffect.GetProperty("after").GetProperty("allocations"));

        JsonElement water = root.GetProperty("traces")[3], waterSetup = water.GetProperty("setup");
        Require(water.GetProperty("name").GetString() == "generated-distillation-of-water" &&
                water.GetProperty("nativeReturn").GetInt32() == 1 &&
                water.GetProperty("statusCalls")[0][1].GetString() == EpisodeTwoItemUseRules.NoEffectMessage,
            "C2 native Distillation of Water result changed.");
        foreach (string key in new[] { "factorySlice", "useSlice", "knowledgeSlice", "queueSlice" })
        {
            JsonElement slice = waterSetup.GetProperty(key);
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 Distillation of Water {key} instruction slice changed.");
        }
        world = RestoreWorld(water.GetProperty("before"));
        handle = waterSetup.GetProperty("itemHandle").GetUInt16();
        var waterSession = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        Require(waterSession.Snapshot().Bag.Any(item => item.Handle == handle && item.Name == "A Potion" && item.CanUse),
            "C2 generated Distillation of Water is not exposed as a usable unknown potion.");
        EpisodeTwoItemUseResult waterResult = waterSession.Use(handle);
        world = waterSession.World;
        expectedData = Convert.FromHexString(water.GetProperty("after").GetProperty("dataSegment").GetString()!);
        Require(waterResult.Message == EpisodeTwoItemUseRules.NoEffectMessage && waterResult.State.Bag.All(item => item.Handle != handle) &&
                world.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedData.AsSpan(0x0CF2, 0x3000)) &&
                world.Player.Data.AsSpan(0x3D0A, 4).SequenceEqual(expectedData.AsSpan(0x3D0A, 4)) &&
                world.Player.Data[0x3D7C] == expectedData[0x3D7C] &&
                world.Player.Data.AsSpan(0x4D5C, 3).SequenceEqual(expectedData.AsSpan(0x4D5C, 3)) &&
                world.Player.Data.AsSpan(0x4FCA, 4).SequenceEqual(expectedData.AsSpan(0x4FCA, 4)),
            "C2 managed Distillation of Water message, consumption, discovery, time, calendar or RNG differs from native.");
        CompareRecords(new ItemStore(world, image).Records, water.GetProperty("after").GetProperty("allocations"));

        JsonElement objects = root.GetProperty("traces")[4], objectsSetup = objects.GetProperty("setup");
        Require(objects.GetProperty("name").GetString() == "generated-detect-objects-potion" &&
                objects.GetProperty("nativeReturn").GetInt32() == 1 &&
                objects.GetProperty("statusCalls")[0][0].GetInt32() == 0 &&
                objects.GetProperty("statusCalls")[0][1].GetString() == "You sense objects" &&
                objects.GetProperty("revealedCells").GetArrayLength() == 2,
            "C2 native Detect Objects potion result changed.");
        foreach (string key in new[] { "factorySlice", "useSlice", "effectSlice", "objectScanSlice", "knowledgeSlice", "queueSlice" })
        {
            JsonElement slice = objectsSetup.GetProperty(key);
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 Detect Objects {key} instruction slice changed.");
        }
        world = RestoreWorld(objects.GetProperty("before"));
        handle = objectsSetup.GetProperty("itemHandle").GetUInt16();
        var objectsSession = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        Require(objectsSession.Snapshot().Bag.Any(item => item.Handle == handle && item.Name == "A Potion" && item.CanUse),
            "C2 generated Detect Objects is not exposed as a usable unknown potion.");
        EpisodeTwoItemUseResult objectsResult = objectsSession.Use(handle);
        world = objectsSession.World;
        expectedData = Convert.FromHexString(objects.GetProperty("after").GetProperty("dataSegment").GetString()!);
        Require(objectsResult.Message == "You sense objects" && objectsResult.State.Bag.All(item => item.Handle != handle) &&
                world.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedData.AsSpan(0x0CF2, 0x3000)) &&
                world.Player.Data.AsSpan(0x3D0A, 4).SequenceEqual(expectedData.AsSpan(0x3D0A, 4)) &&
                world.Player.Data[0x3D7C] == expectedData[0x3D7C] &&
                world.Player.Data.AsSpan(0x4D5C, 3).SequenceEqual(expectedData.AsSpan(0x4D5C, 3)) &&
                world.Player.Data.AsSpan(0x4FCA, 4).SequenceEqual(expectedData.AsSpan(0x4FCA, 4)),
            "C2 managed Detect Objects reveal, message, consumption, discovery, time, calendar or RNG differs from native.");
        CompareRecords(new ItemStore(world, image).Records, objects.GetProperty("after").GetProperty("allocations"));

        for (int index = 5; index < 11; index++)
        {
            JsonElement mana = root.GetProperty("traces")[index], manaSetup = mana.GetProperty("setup");
            ushort subtype = manaSetup.GetProperty("factorySubtype").GetUInt16();
            short maximumMana = manaSetup.GetProperty("maximumMana").GetInt16();
            short expectedMana = manaSetup.GetProperty("expectedMana").GetInt16();
            Require(mana.GetProperty("name").GetString() == $"generated-mana-potion-subtype-{subtype}-max-{maximumMana}" &&
                    mana.GetProperty("nativeReturn").GetInt32() == 1 &&
                    mana.GetProperty("statusCalls")[0][1].GetString() == "You feel full of mystic power!",
                $"C2 native mana potion result changed for subtype {subtype}, maximum {maximumMana}.");
            foreach (string key in new[] { "factorySlice", "useSlice", "effectSlice", "knowledgeSlice", "queueSlice" })
            {
                JsonElement slice = manaSetup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 mana potion {key} instruction slice changed.");
            }
            world = RestoreWorld(mana.GetProperty("before"));
            handle = manaSetup.GetProperty("itemHandle").GetUInt16();
            var manaSession = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
            Require(manaSession.Snapshot().Bag.Any(item => item.Handle == handle && item.Name == "A Potion" && item.CanUse),
                $"C2 generated mana potion subtype {subtype} is not exposed as a usable unknown potion.");
            EpisodeTwoItemUseResult manaResult = manaSession.Use(handle);
            world = manaSession.World;
            expectedData = Convert.FromHexString(mana.GetProperty("after").GetProperty("dataSegment").GetString()!);
            Require(manaResult.Message == "You feel full of mystic power!" && manaResult.State.Bag.All(item => item.Handle != handle) &&
                    ItemStore.Word(world.Player.Data, 0x4E06) == expectedMana &&
                    world.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedData.AsSpan(0x0CF2, 0x3000)) &&
                    world.Player.Data.AsSpan(0x3D0A, 4).SequenceEqual(expectedData.AsSpan(0x3D0A, 4)) &&
                    world.Player.Data.AsSpan(0x3D7C, 4).SequenceEqual(expectedData.AsSpan(0x3D7C, 4)) &&
                    world.Player.Data.AsSpan(0x4D5C, 3).SequenceEqual(expectedData.AsSpan(0x4D5C, 3)) &&
                    world.Player.Data.AsSpan(0x4FCA, 4).SequenceEqual(expectedData.AsSpan(0x4FCA, 4)),
                $"C2 managed mana potion subtype {subtype} differs from native at maximum mana {maximumMana}.");
            CompareRecords(new ItemStore(world, image).Records, mana.GetProperty("after").GetProperty("allocations"));
        }

        for (int index = 11; index < 23; index++)
        {
            JsonElement heal = root.GetProperty("traces")[index], healSetup = heal.GetProperty("setup");
            ushort initialHealth = healSetup.GetProperty("health").GetUInt16();
            ushort expectedHealth = healSetup.GetProperty("expectedHealth").GetUInt16();
            int subtype = healSetup.GetProperty("factorySubtype").GetInt32();
            int kind = healSetup.GetProperty("factoryKind").GetInt32();
            string itemKind = kind == 1 ? "potion" : "scroll";
            string itemName = kind == 1 ? "A Potion" : "A Scroll";
            string effect = subtype is 2 or 5 ? "Heal Minor Wounds" : "Heal Medium Wounds";
            Require(heal.GetProperty("name").GetString() == $"generated-{itemKind}-{effect.ToLowerInvariant().Replace(' ', '-')}-health-{initialHealth}" &&
                    heal.GetProperty("nativeReturn").GetInt32() == 1 &&
                    heal.GetProperty("statusCalls")[0][1].GetString() == "You feel healthier!",
                $"C2 native {effect} {itemKind} result changed at {initialHealth}/{healSetup.GetProperty("maximumHealth").GetUInt16()} health.");
            foreach (string key in new[] { "factorySlice", "useSlice", "knowledgeSlice", "queueSlice" })
            {
                JsonElement slice = healSetup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 {effect} {itemKind} {key} instruction slice changed.");
            }
            world = RestoreWorld(heal.GetProperty("before"));
            handle = healSetup.GetProperty("itemHandle").GetUInt16();
            var healSession = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
            Require(healSession.Snapshot().Bag.Any(item => item.Handle == handle && item.Name == itemName && item.CanUse),
                $"C2 generated {effect} {itemKind} is not exposed as a usable unknown item.");
            EpisodeTwoItemUseResult healResult = healSession.Use(handle);
            world = healSession.World;
            expectedData = Convert.FromHexString(heal.GetProperty("after").GetProperty("dataSegment").GetString()!);
            Require(healResult.Message == "You feel healthier!" && healResult.State.Bag.All(item => item.Handle != handle) &&
                    ItemStore.Word(world.Player.Data, 0x4E02) == expectedHealth &&
                    world.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedData.AsSpan(0x0CF2, 0x3000)) &&
                    world.Player.Data.AsSpan(0x3D0A, 4).SequenceEqual(expectedData.AsSpan(0x3D0A, 4)) &&
                    world.Player.Data.AsSpan(kind == 1 ? 0x3D7C : 0x3D8C, subtype / 8 + 1)
                        .SequenceEqual(expectedData.AsSpan(kind == 1 ? 0x3D7C : 0x3D8C, subtype / 8 + 1)) &&
                    world.Player.Data.AsSpan(0x4D5C, 3).SequenceEqual(expectedData.AsSpan(0x4D5C, 3)) &&
                    world.Player.Data.AsSpan(0x4FCA, 4).SequenceEqual(expectedData.AsSpan(0x4FCA, 4)),
                $"C2 managed {effect} {itemKind} use differs from native at {initialHealth}/{healSetup.GetProperty("maximumHealth").GetUInt16()} health.");
            CompareRecords(new ItemStore(world, image).Records, heal.GetProperty("after").GetProperty("allocations"));
        }

        for (int index = 29; index < 37; index++)
        {
            JsonElement heal = root.GetProperty("traces")[index], healSetup = heal.GetProperty("setup");
            ushort initialHealth = healSetup.GetProperty("health").GetUInt16();
            ushort expectedHealth = healSetup.GetProperty("expectedHealth").GetUInt16();
            int subtype = healSetup.GetProperty("factorySubtype").GetInt32();
            string effect = subtype == 16 ? "Heal Major Wounds" : "Healing";
            Require(heal.GetProperty("name").GetString() == $"generated-potion-{effect.ToLowerInvariant().Replace(' ', '-')}-health-{initialHealth}" &&
                    heal.GetProperty("nativeReturn").GetInt32() == 1 &&
                    heal.GetProperty("statusCalls")[0][1].GetString() == "You feel healthier!",
                $"C2 native {effect} potion result changed at {initialHealth}/{healSetup.GetProperty("maximumHealth").GetUInt16()} health.");
            foreach (string key in new[] { "factorySlice", "useSlice", "knowledgeSlice", "queueSlice" })
            {
                JsonElement slice = healSetup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 {effect} potion {key} instruction slice changed.");
            }
            world = RestoreWorld(heal.GetProperty("before"));
            handle = healSetup.GetProperty("itemHandle").GetUInt16();
            var healSession = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
            Require(healSession.Snapshot().Bag.Any(item => item.Handle == handle && item.Name == "A Potion" && item.CanUse),
                $"C2 generated {effect} potion is not exposed as a usable unknown item.");
            var before = healSession.Snapshot();
            EpisodeTwoItemUseResult healResult = healSession.Use(handle);
            world = healSession.World;
            expectedData = Convert.FromHexString(heal.GetProperty("after").GetProperty("dataSegment").GetString()!);
            Require(healResult.Message == "You feel healthier!" && healResult.State.Bag.All(item => item.Handle != handle) &&
                    healResult.State.Clock - before.Clock == 100 && ItemStore.Word(world.Player.Data, 0x4E02) == expectedHealth &&
                    world.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedData.AsSpan(0x0CF2, 0x3000)) &&
                    world.Player.Data.AsSpan(0x3D0A, 4).SequenceEqual(expectedData.AsSpan(0x3D0A, 4)) &&
                    world.Player.Data.AsSpan(0x3D7C, 4).SequenceEqual(expectedData.AsSpan(0x3D7C, 4)) &&
                    world.Player.Data.AsSpan(0x4D5C, 3).SequenceEqual(expectedData.AsSpan(0x4D5C, 3)) &&
                    world.Player.Data.AsSpan(0x4FCA, 4).SequenceEqual(expectedData.AsSpan(0x4FCA, 4)),
                $"C2 managed {effect} potion use differs from native at {initialHealth}/{healSetup.GetProperty("maximumHealth").GetUInt16()} health.");
            CompareRecords(new ItemStore(world, image).Records, heal.GetProperty("after").GetProperty("allocations"));
        }

        for (int index = 37; index < 42; index++)
        {
            JsonElement mapScroll = root.GetProperty("traces")[index], mapSetup = mapScroll.GetProperty("setup");
            int subtype = mapSetup.GetProperty("factorySubtype").GetInt32();
            string itemName = subtype == 18 ? "Scroll of Map Quadrant" : "Scroll of Map Level";
            string expectedTraceName = subtype == 18
                ? $"generated-map-quadrant-scroll-{mapSetup.GetProperty("playerPosition")[0].GetInt32()}-{mapSetup.GetProperty("playerPosition")[1].GetInt32()}"
                : "generated-map-level-scroll";
            Require(mapScroll.GetProperty("name").GetString() == expectedTraceName &&
                    mapSetup.GetProperty("factoryKind").GetInt32() == 2 && mapScroll.GetProperty("nativeReturn").GetInt32() == 1 &&
                    mapScroll.GetProperty("statusCalls")[0][1].GetString() == "You feel knowledgable!",
                $"C2 native {itemName} result changed.");
            foreach (string key in new[] { "factorySlice", "useSlice", "effectSlice", "mapRevealSlice", "knowledgeSlice", "queueSlice" })
            {
                JsonElement slice = mapSetup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 {itemName} {key} instruction slice changed.");
            }
            world = RestoreWorld(mapScroll.GetProperty("before"));
            handle = mapSetup.GetProperty("itemHandle").GetUInt16();
            var mapSession = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
            var mapBefore = mapSession.Snapshot();
            Require(mapBefore.Bag.Any(item => item.Handle == handle && item.Name == "A Scroll" && item.CanUse),
                $"C2 generated {itemName} is not exposed as a usable scroll: expected handle {handle:x4}; bag=" +
                string.Join(";", mapBefore.Bag.Select(item => $"{item.Handle:x4}:{item.Name}:{item.CanUse}")));
            EpisodeTwoItemUseResult mapResult = mapSession.Use(handle);
            world = mapSession.World;
            expectedData = Convert.FromHexString(mapScroll.GetProperty("after").GetProperty("dataSegment").GetString()!);
            Require(mapResult.Message == "You feel knowledgable!" && mapResult.State.Bag.All(item => item.Handle != handle) &&
                    mapResult.State.Clock - mapBefore.Clock == 100 &&
                    world.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedData.AsSpan(0x0CF2, 0x3000)) &&
                    world.Player.Data.AsSpan(0x3D0A, 4).SequenceEqual(expectedData.AsSpan(0x3D0A, 4)) &&
                    world.Player.Data.AsSpan(0x3D8C, 5).SequenceEqual(expectedData.AsSpan(0x3D8C, 5)) &&
                    world.Player.Data.AsSpan(0x4D5C, 3).SequenceEqual(expectedData.AsSpan(0x4D5C, 3)) &&
                    world.Player.Data.AsSpan(0x4FCA, 4).SequenceEqual(expectedData.AsSpan(0x4FCA, 4)),
                $"C2 managed {itemName} revealed map, message, knowledge, time, RNG or consumption differs from native.");
            CompareRecords(new ItemStore(world, image).Records, mapScroll.GetProperty("after").GetProperty("allocations"));
        }

        for (int index = 42; index < 44; index++)
        {
            JsonElement book = root.GetProperty("traces")[index], bookSetup = book.GetProperty("setup");
            bool alreadyKnown = bookSetup.GetProperty("alreadyKnown").GetBoolean();
            int spellIndex = bookSetup.GetProperty("spellIndex").GetInt32();
            string spellName = spellIndex == 1 ? "Detect Objects" : throw new InvalidDataException("Unexpected C2 spell-learning fixture index.");
            string itemName = alreadyKnown ? $"Spell Book: {spellName}" : "A Book of Spells";
            string itemMessage = book.GetProperty("statusCalls")[0][1].GetString()!;
            Require(book.GetProperty("name").GetString() == (alreadyKnown ? "generated-spell-learning-book-known" : "generated-spell-learning-book") &&
                    book.GetProperty("nativeReturn").GetInt32() == 1 && book.GetProperty("statusCalls").GetArrayLength() == 1,
                $"C2 native spell-learning book result changed for known={alreadyKnown}.");
            foreach (string key in new[] { "factorySlice", "useSlice", "spellLearnSlice", "spellMenuSlice", "knowledgeSlice", "queueSlice" })
            {
                JsonElement slice = bookSetup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 spell-learning book {key} instruction slice changed.");
            }
            world = RestoreWorld(book.GetProperty("before"));
            handle = bookSetup.GetProperty("itemHandle").GetUInt16();
            Require(EpisodeTwoItemUseRules.IsSpellLearningBook(world.Player.Items[handle]),
                $"C2 native spell-learning fixture record is not recognized: {Convert.ToHexStringLower(world.Player.Items[handle])}.");
            var bookSession = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
            var bookBefore = bookSession.Snapshot();
            Require(bookBefore.Bag.Any(item => item.Handle == handle && item.Name == itemName && item.CanUse),
                $"C2 generated spell-learning book name or use gate differs for known={alreadyKnown}.");
            EpisodeTwoItemUseResult bookResult = bookSession.Use(handle);
            world = bookSession.World;
            expectedData = Convert.FromHexString(book.GetProperty("after").GetProperty("dataSegment").GetString()!);
            Require(bookResult.Message == itemMessage && bookResult.State.Bag.All(item => item.Handle != handle) &&
                    bookResult.State.Clock - bookBefore.Clock == 100 &&
                    world.Player.Data.AsSpan(0x558, 480).SequenceEqual(expectedData.AsSpan(0x558, 480)) &&
                    world.Player.Data.AsSpan(0x73A, 20).SequenceEqual(expectedData.AsSpan(0x73A, 20)) &&
                    world.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedData.AsSpan(0x0CF2, 0x3000)) &&
                    world.Player.Data.AsSpan(0x3D0A, 4).SequenceEqual(expectedData.AsSpan(0x3D0A, 4)) &&
                    world.Player.Data.AsSpan(0x3D8C, 4).SequenceEqual(expectedData.AsSpan(0x3D8C, 4)) &&
                    world.Player.Data.AsSpan(0x4D5C, 3).SequenceEqual(expectedData.AsSpan(0x4D5C, 3)) &&
                    world.Player.Data.AsSpan(0x4FCA, 4).SequenceEqual(expectedData.AsSpan(0x4FCA, 4)),
                $"C2 managed spell-learning book use differs from native for known={alreadyKnown}.");
            CompareRecords(new ItemStore(world, image).Records, book.GetProperty("after").GetProperty("allocations"));
        }

        for (int index = 44; index < 46; index++)
        {
            JsonElement levitation = root.GetProperty("traces")[index], levitationSetup = levitation.GetProperty("setup");
            bool potion = levitationSetup.GetProperty("factoryKind").GetInt32() == 1;
            Require(levitation.GetProperty("name").GetString() == (potion ? "generated-levitation-potion" : "generated-levitation-scroll") &&
                    levitation.GetProperty("nativeReturn").GetInt32() == 1 &&
                    levitation.GetProperty("statusCalls")[0][1].GetString() == "You float into the air!" &&
                    levitationSetup.GetProperty("duration").GetInt32() == (potion ? 30 : 15),
                $"C2 native Levitation {(potion ? "potion" : "scroll")} result changed.");
            foreach (string key in new[] { "factorySlice", "useSlice", "effectSlice", "knowledgeSlice", "queueSlice" })
            {
                JsonElement slice = levitationSetup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 Levitation {key} instruction slice changed.");
            }
            world = RestoreWorld(levitation.GetProperty("before"));
            handle = levitationSetup.GetProperty("itemHandle").GetUInt16();
            var levitationSession = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
            string expectedName = potion ? "A Potion" : "A Scroll";
            var levitationBefore = levitationSession.Snapshot();
            Require(levitationBefore.Bag.Any(item => item.Handle == handle && item.Name == expectedName && item.CanUse),
                $"C2 generated Levitation {(potion ? "potion" : "scroll")} is not exposed as usable.");
            EpisodeTwoItemUseResult levitationResult = levitationSession.Use(handle);
            world = levitationSession.World;
            expectedData = Convert.FromHexString(levitation.GetProperty("after").GetProperty("dataSegment").GetString()!);
            Require(levitationResult.Message == "You float into the air!" && levitationResult.State.Bag.All(item => item.Handle != handle) &&
                    levitationResult.State.Clock - levitationBefore.Clock == 100 &&
                    world.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedData.AsSpan(0x0CF2, 0x3000)) &&
                    world.Player.Data.AsSpan(0x3D0A, 4).SequenceEqual(expectedData.AsSpan(0x3D0A, 4)) &&
                    world.Player.Data[potion ? 0x3D7C : 0x3D8D] == expectedData[potion ? 0x3D7C : 0x3D8D] &&
                    ItemStore.Word(world.Player.Data, 0x4A34) == ItemStore.Word(expectedData, 0x4A34) &&
                    world.Player.Data.AsSpan(0x4F1E, 10).SequenceEqual(expectedData.AsSpan(0x4F1E, 10)) &&
                    world.Player.Data.AsSpan(0x4D5C, 3).SequenceEqual(expectedData.AsSpan(0x4D5C, 3)) &&
                    world.Player.Data.AsSpan(0x4FCA, 4).SequenceEqual(expectedData.AsSpan(0x4FCA, 4)),
                $"C2 managed Levitation {(potion ? "potion" : "scroll")} message, timer, discovery, time, RNG or consumption differs from native.");
            CompareRecords(new ItemStore(world, image).Records, levitation.GetProperty("after").GetProperty("allocations"));
            if (potion)
            {
                Require(levitationSession.Move(1).Moved && levitationSession.Move(1).Moved,
                    "C2 Levitation item did not permit the two captured level-two corridor moves before the day boundary.");
                EpisodeTwoMoveResult expiryMove = levitationSession.Move(1);
                world = levitationSession.World;
                Require(expiryMove.Moved && expiryMove.Message is null &&
                        ItemStore.Word(world.Player.Data, 0x4A34) == 1 && ItemStore.Word(world.Player.Data, 0x4F1E) == 29 &&
                        world.Player.Data.AsSpan(0x4F20, 8).SequenceEqual(expectedData.AsSpan(0x4F20, 8)),
                    "C2 movement day rollover did not decrement the active Levitation timer without firing its expiry callback.");
            }
        }

        JsonElement refusedLevitation = root.GetProperty("traces")[44];
        RecoveredEpisodeTwoStartWorld activeEffectWorld = RestoreWorld(refusedLevitation.GetProperty("before"));
        ushort activeEffectHandle = refusedLevitation.GetProperty("setup").GetProperty("itemHandle").GetUInt16();
        activeEffectWorld.Player.Data[0x4A34] = 1;
        activeEffectWorld.Player.Data[0x4F1E] = 30;
        byte[] activeEffectData = activeEffectWorld.Player.Data.ToArray();
        var activeEffectRecords = new ItemStore(activeEffectWorld, image).Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        bool activeEffectRefused = false;
        try { _ = new EpisodeTwoStartSession(image, activeEffectWorld, importedPartOne: false, showPartOneStory: false).Use(activeEffectHandle); }
        catch (NotSupportedException ex) when (ex.Message.Contains("existing timed effect is not recovered", StringComparison.Ordinal)) { activeEffectRefused = true; }
        var afterActiveEffectRecords = new ItemStore(activeEffectWorld, image).Records;
        Require(activeEffectRefused && activeEffectWorld.Player.Data.AsSpan().SequenceEqual(activeEffectData) &&
                activeEffectRecords.Count == afterActiveEffectRecords.Count &&
                activeEffectRecords.All(pair => afterActiveEffectRecords.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)),
            "C2 Levitation use with an active effect did not refuse without mutation.");

        JsonElement activeLevitation = root.GetProperty("traces")[51];
        Require(activeLevitation.GetProperty("name").GetString() == "generated-levitation-potion-active" &&
                activeLevitation.GetProperty("nativeReturn").GetInt32() == 1 &&
                activeLevitation.GetProperty("statusCalls").GetArrayLength() == 0,
            "C2 native active Levitation potion result changed.");
        RecoveredEpisodeTwoStartWorld activeLevitationWorld = RestoreWorld(activeLevitation.GetProperty("before"));
        ushort activeLevitationHandle = activeLevitation.GetProperty("setup").GetProperty("itemHandle").GetUInt16();
        var activeLevitationSession = new EpisodeTwoStartSession(image, activeLevitationWorld, importedPartOne: false, showPartOneStory: false);
        var activeLevitationBefore = activeLevitationSession.Snapshot();
        EpisodeTwoItemUseResult activeLevitationResult = activeLevitationSession.Use(activeLevitationHandle);
        activeLevitationWorld = activeLevitationSession.World;
        expectedData = Convert.FromHexString(activeLevitation.GetProperty("after").GetProperty("dataSegment").GetString()!);
        Require(activeLevitationResult.Messages.Length == 0 && activeLevitationResult.State.Bag.All(item => item.Handle != activeLevitationHandle) &&
                activeLevitationResult.State.Clock - activeLevitationBefore.Clock == 100 &&
                ItemStore.Word(activeLevitationWorld.Player.Data, 0x4A34) == 2 &&
                activeLevitationWorld.Player.Data.AsSpan(0x4F1E, 10).SequenceEqual(expectedData.AsSpan(0x4F1E, 10)) &&
                activeLevitationWorld.Player.Data.AsSpan(0x4DEC, 2).SequenceEqual(expectedData.AsSpan(0x4DEC, 2)) &&
                activeLevitationWorld.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedData.AsSpan(0x0CF2, 0x3000)) &&
                activeLevitationWorld.Player.Data.AsSpan(0x3D0A, 4).SequenceEqual(expectedData.AsSpan(0x3D0A, 4)) &&
                activeLevitationWorld.Player.Data.AsSpan(0x4D5C, 3).SequenceEqual(expectedData.AsSpan(0x4D5C, 3)) &&
                activeLevitationWorld.Player.Data.AsSpan(0x4FCA, 4).SequenceEqual(expectedData.AsSpan(0x4FCA, 4)),
            "C2 active Levitation potion stack, message, time, RNG or consumption differs from native.");
        CompareRecords(new ItemStore(activeLevitationWorld, image).Records, activeLevitation.GetProperty("after").GetProperty("allocations"));
        CheckDetectMonstersStackFixture(image);
        CheckGeneratedFloorItemUseFixture(image, "episode-2-generated-floor-item-use-oracle.json.gz",
            GeneratedFloorItemUseLevelThreeFixtureHash, GeneratedFloorItemUseLevelThreeResultHash, 3);
        CheckGeneratedFloorItemUseFixture(image, "episode-2-generated-floor-item-use-level4-oracle.json.gz",
            GeneratedFloorItemUseLevelFourFixtureHash, GeneratedFloorItemUseLevelFourResultHash, 4);
        CheckGeneratedFloorItemUseFixture(image, "episode-2-generated-floor-item-use-level5-oracle.json.gz",
            GeneratedFloorItemUseLevelFiveFixtureHash, GeneratedFloorItemUseLevelFiveResultHash, 5);
        for (int floor = 3; floor <= 5; floor++)
        {
            int fixtureIndex = (floor - 3) * 2;
            CheckGeneratedFloorItemUseFixture(image,
                $"episode-2-generated-floor-spell-learning-book-level{floor}-oracle.json.gz",
                GeneratedFloorSpellBookFixtureHashes[fixtureIndex],
                GeneratedFloorSpellBookFixtureHashes[fixtureIndex + 1], checked((ushort)floor));
            CheckGeneratedFloorItemUseFixture(image,
                $"episode-2-generated-floor-shield-scroll-level{floor}-oracle.json.gz",
                GeneratedFloorShieldScrollFixtureHashes[fixtureIndex],
                GeneratedFloorShieldScrollFixtureHashes[fixtureIndex + 1], checked((ushort)floor));
        }
        for (int floor = 3; floor <= 5; floor++)
        {
            int fixtureIndex = (floor - 3) * 2;
            CheckGeneratedFloorItemUseFixture(image,
                $"episode-2-generated-floor-actorful-shield-scroll-level{floor}-oracle.json.gz",
                GeneratedFloorActorfulShieldScrollFixtureHashes[fixtureIndex],
                GeneratedFloorActorfulShieldScrollFixtureHashes[fixtureIndex + 1], checked((ushort)floor));
        }
        for (int floor = 3; floor <= 5; floor++)
        {
            int fixtureIndex = (floor - 3) * 2;
            CheckGeneratedFloorItemUseFixture(image,
                $"episode-2-generated-floor-actorful-shield-scroll-level{floor}-repeat-active-oracle.json.gz",
                GeneratedFloorActorfulShieldScrollRepeatFixtureHashes[fixtureIndex],
                GeneratedFloorActorfulShieldScrollRepeatFixtureHashes[fixtureIndex + 1], checked((ushort)floor));
        }
        for (int floor = 3; floor <= 5; floor++)
        {
            int fixtureIndex = (floor - 3) * 2;
            CheckGeneratedFloorItemUseFixture(image,
                $"episode-2-generated-floor-actorful-shield-scroll-level{floor}-repeat-active-twice-oracle.json.gz",
                GeneratedFloorActorfulShieldScrollThirdUseFixtureHashes[fixtureIndex],
                GeneratedFloorActorfulShieldScrollThirdUseFixtureHashes[fixtureIndex + 1], checked((ushort)floor));
        }
        CheckActorfulShieldFourthUse(image);
        foreach (int level in new[] { 4, 5 })
        {
            int fixtureIndex = (level - 4) * 2;
            CheckActorfulShieldFourthUse(image, level,
                GeneratedFloorActorfulShieldFourthUseExtraHashes[fixtureIndex],
                GeneratedFloorActorfulShieldFourthUseExtraHashes[fixtureIndex + 1]);
        }
        for (int level = 3; level <= 5; level++)
            CheckActorfulShieldSixthUse(image, level,
                GeneratedFloorActorfulShieldSixthUseHashes[(level - 3) * 2],
                GeneratedFloorActorfulShieldSixthUseHashes[(level - 3) * 2 + 1],
                GeneratedFloorActorfulShieldSixthUseTraceHashes[level - 3]);
        CheckActorfulShieldFifthUse(image);
        foreach (int level in new[] { 4, 5 })
        {
            int fixtureIndex = (level - 4) * 2;
            CheckActorfulShieldFifthUse(image, level,
                GeneratedFloorActorfulShieldFifthUseExtraHashes[fixtureIndex],
                GeneratedFloorActorfulShieldFifthUseExtraHashes[fixtureIndex + 1]);
        }
        CheckGeneratedFloorItemUseFixture(image,
            "episode-2-generated-floor-shield-scroll-level3-repeat-active-hour5-oracle.json.gz",
            GeneratedFloorShieldScrollRepeatHourFiveFixtureHash, GeneratedFloorShieldScrollRepeatHourFiveResultHash, 3);
        CheckGeneratedFloorItemUseFixture(image,
            "episode-2-generated-floor-shield-scroll-level3-repeat-active-oracle.json.gz",
            GeneratedFloorShieldScrollRepeatDayFixtureHash, GeneratedFloorShieldScrollRepeatDayResultHash, 3);
        CheckGeneratedFloorItemUseFixture(image, "episode-2-generated-floor-minor-healing-level3-oracle.json.gz",
            GeneratedFloorHealingLevelThreeFixtureHash, GeneratedFloorHealingLevelThreeResultHash, 3);
        CheckGeneratedFloorItemUseFixture(image, "episode-2-generated-floor-actorful-healing-level3-oracle.json.gz",
            GeneratedFloorActorfulHealingFixtureHash, GeneratedFloorActorfulHealingResultHash, 3);
        CheckGeneratedFloorItemUseFixture(image,
            "episode-2-generated-floor-actorful-levitation-potion-level3-oracle.json.gz",
            GeneratedFloorActorfulLevitationFixtureHash, GeneratedFloorActorfulLevitationResultHash, 3);
        CheckGeneratedFloorItemUseFixture(image,
            "episode-2-generated-floor-actorful-levitation-potion-level4-oracle.json.gz",
            GeneratedFloorActorfulLevitationLevelFourFixtureHash, GeneratedFloorActorfulLevitationLevelFourResultHash, 4);
        CheckGeneratedFloorItemUseFixture(image,
            "episode-2-generated-floor-actorful-levitation-potion-level5-oracle.json.gz",
            GeneratedFloorActorfulLevitationLevelFiveFixtureHash, GeneratedFloorActorfulLevitationLevelFiveResultHash, 5);
        CheckGeneratedFloorItemUseFixture(image,
            "episode-2-generated-floor-actorful-healing-level3-kind1-subtype10-oracle.json.gz",
            GeneratedFloorActorfulMediumHealingFixtureHash, GeneratedFloorActorfulMediumHealingResultHash, 3);
        CheckGeneratedFloorItemUseFixture(image,
            "episode-2-generated-floor-actorful-healing-level3-kind1-subtype16-oracle.json.gz",
            GeneratedFloorActorfulMajorHealingFixtureHash, GeneratedFloorActorfulMajorHealingResultHash, 3);
        CheckGeneratedFloorItemUseFixture(image,
            "episode-2-generated-floor-actorful-healing-level3-kind1-subtype27-oracle.json.gz",
            GeneratedFloorActorfulHealingFixtureHash2, GeneratedFloorActorfulHealingResultHash2, 3);
        CheckGeneratedFloorItemUseFixture(image,
            "episode-2-generated-floor-actorful-healing-level3-kind2-subtype5-oracle.json.gz",
            GeneratedFloorActorfulMinorScrollFixtureHash, GeneratedFloorActorfulMinorScrollResultHash, 3);
        CheckGeneratedFloorItemUseFixture(image,
            "episode-2-generated-floor-actorful-healing-level3-kind2-subtype31-oracle.json.gz",
            GeneratedFloorActorfulMediumScrollFixtureHash, GeneratedFloorActorfulMediumScrollResultHash, 3);
        CheckGeneratedFloorItemUseFixture(image, "episode-2-generated-floor-actorful-healing-level4-oracle.json.gz",
            GeneratedFloorActorfulLevelFourHealingFixtureHash, GeneratedFloorActorfulLevelFourHealingResultHash, 4);
        CheckGeneratedFloorItemUseFixture(image, "episode-2-generated-floor-actorful-healing-level4-kind1-subtype10-oracle.json.gz",
            GeneratedFloorActorfulLevelFourMediumHealingFixtureHash, GeneratedFloorActorfulLevelFourMediumHealingResultHash, 4);
        CheckGeneratedFloorItemUseFixture(image, "episode-2-generated-floor-actorful-healing-level4-kind1-subtype16-oracle.json.gz",
            GeneratedFloorActorfulLevelFourMajorHealingFixtureHash, GeneratedFloorActorfulLevelFourMajorHealingResultHash, 4);
        CheckGeneratedFloorItemUseFixture(image, "episode-2-generated-floor-actorful-healing-level4-kind1-subtype27-oracle.json.gz",
            GeneratedFloorActorfulLevelFourHealingPotionFixtureHash, GeneratedFloorActorfulLevelFourHealingPotionResultHash, 4);
        CheckGeneratedFloorItemUseFixture(image, "episode-2-generated-floor-actorful-healing-level4-kind2-subtype5-oracle.json.gz",
            GeneratedFloorActorfulLevelFourMinorScrollFixtureHash, GeneratedFloorActorfulLevelFourMinorScrollResultHash, 4);
        CheckGeneratedFloorItemUseFixture(image, "episode-2-generated-floor-actorful-healing-level4-kind2-subtype31-oracle.json.gz",
            GeneratedFloorActorfulLevelFourMediumScrollFixtureHash, GeneratedFloorActorfulLevelFourMediumScrollResultHash, 4);
        CheckGeneratedFloorItemUseFixture(image, "episode-2-generated-floor-actorful-healing-level5-oracle.json.gz",
            GeneratedFloorActorfulLevelFiveHealingFixtureHash, GeneratedFloorActorfulLevelFiveHealingResultHash, 5);
        CheckGeneratedFloorItemUseFixture(image, "episode-2-generated-floor-actorful-healing-level5-kind1-subtype10-oracle.json.gz",
            GeneratedFloorActorfulLevelFiveMediumHealingFixtureHash, GeneratedFloorActorfulLevelFiveMediumHealingResultHash, 5);
        CheckGeneratedFloorItemUseFixture(image, "episode-2-generated-floor-actorful-healing-level5-kind1-subtype16-oracle.json.gz",
            GeneratedFloorActorfulLevelFiveMajorHealingFixtureHash, GeneratedFloorActorfulLevelFiveMajorHealingResultHash, 5);
        CheckGeneratedFloorItemUseFixture(image, "episode-2-generated-floor-actorful-healing-level5-kind1-subtype27-oracle.json.gz",
            GeneratedFloorActorfulLevelFiveHealingPotionFixtureHash, GeneratedFloorActorfulLevelFiveHealingPotionResultHash, 5);
        CheckGeneratedFloorItemUseFixture(image, "episode-2-generated-floor-actorful-healing-level5-kind2-subtype5-oracle.json.gz",
            GeneratedFloorActorfulLevelFiveMinorScrollFixtureHash, GeneratedFloorActorfulLevelFiveMinorScrollResultHash, 5);
        CheckGeneratedFloorItemUseFixture(image, "episode-2-generated-floor-actorful-healing-level5-kind2-subtype31-oracle.json.gz",
            GeneratedFloorActorfulLevelFiveMediumScrollFixtureHash, GeneratedFloorActorfulLevelFiveMediumScrollResultHash, 5);
        int actorfulManaVariant = 0;
        foreach (int floor in new[] { 3, 4, 5 })
            foreach (int subtype in new[] { 12, 17, 28 })
            {
                CheckGeneratedFloorItemUseFixture(image,
                    $"episode-2-generated-floor-actorful-mana-level{floor}-subtype{subtype}-oracle.json.gz",
                    GeneratedFloorActorfulManaFixtureHashes[actorfulManaVariant],
                    GeneratedFloorActorfulManaFixtureHashes[actorfulManaVariant + 1], checked((ushort)floor));
                actorfulManaVariant += 2;
            }
        int actorfulAttributeVariant = 0;
        foreach (int floor in new[] { 3, 4, 5 })
            foreach (int subtype in new[] { 34, 35, 36, 38, 39, 40 })
            {
                CheckGeneratedFloorItemUseFixture(image,
                    $"episode-2-generated-floor-actorful-attribute-change-level{floor}-subtype{subtype}-oracle.json.gz",
                    GeneratedFloorActorfulAttributeChangeFixtureHashes[actorfulAttributeVariant],
                    GeneratedFloorActorfulAttributeChangeFixtureHashes[actorfulAttributeVariant + 1], checked((ushort)floor));
                actorfulAttributeVariant += 2;
            }
        CheckGeneratedFloorItemUseFixture(image,
            "episode-2-generated-floor-actorful-attribute-change-level3-subtype37-oracle.json.gz",
            GeneratedFloorActorfulAttributeChangeFixtureHashes[36], GeneratedFloorActorfulAttributeChangeFixtureHashes[37], 3);
        CheckGeneratedFloorItemUseFixture(image,
            "episode-2-generated-floor-actorful-attribute-change-level3-subtype41-oracle.json.gz",
            GeneratedFloorActorfulAttributeChangeFixtureHashes[38], GeneratedFloorActorfulAttributeChangeFixtureHashes[39], 3);
        int actorfulDexterityVariant = 40;
        foreach (int floor in new[] { 4, 5 })
            foreach (int subtype in new[] { 37, 41 })
            {
                CheckGeneratedFloorItemUseFixture(image,
                    $"episode-2-generated-floor-actorful-attribute-change-level{floor}-subtype{subtype}-oracle.json.gz",
                    GeneratedFloorActorfulAttributeChangeFixtureHashes[actorfulDexterityVariant],
                    GeneratedFloorActorfulAttributeChangeFixtureHashes[actorfulDexterityVariant + 1], checked((ushort)floor));
                actorfulDexterityVariant += 2;
            }
        int actorfulRestoreAttributeVariant = 0;
        foreach (int floor in new[] { 3, 4, 5 })
            foreach (int subtype in new[] { 23, 24, 25, 26 })
            {
                CheckGeneratedFloorItemUseFixture(image,
                    $"episode-2-generated-floor-actorful-restore-attribute-level{floor}-subtype{subtype}-oracle.json.gz",
                    GeneratedFloorActorfulRestoreAttributeFixtureHashes[actorfulRestoreAttributeVariant],
                    GeneratedFloorActorfulRestoreAttributeFixtureHashes[actorfulRestoreAttributeVariant + 1], checked((ushort)floor));
                actorfulRestoreAttributeVariant += 2;
            }
        int actorfulRestoreAttributeLossVariant = 0;
        foreach (int floor in new[] { 3, 4, 5 })
            foreach (int subtype in new[] { 23, 24, 25, 26 })
            {
                CheckGeneratedFloorItemUseFixture(image,
                    $"episode-2-generated-floor-actorful-restore-attribute-active-loss-level{floor}-subtype{subtype}-oracle.json.gz",
                    GeneratedFloorActorfulRestoreAttributeActiveLossFixtureHashes[actorfulRestoreAttributeLossVariant],
                    GeneratedFloorActorfulRestoreAttributeActiveLossFixtureHashes[actorfulRestoreAttributeLossVariant + 1], checked((ushort)floor));
                actorfulRestoreAttributeLossVariant += 2;
            }
        int actorfulRestoreAttributeModifier2LossVariant = 0;
        foreach (int floor in new[] { 3, 4, 5 })
            foreach (int subtype in new[] { 23, 24, 25, 26 })
            {
                CheckGeneratedFloorItemUseFixture(image,
                    $"episode-2-generated-floor-actorful-restore-attribute-active-modifier2-loss-level{floor}-subtype{subtype}-oracle.json.gz",
                    GeneratedFloorActorfulRestoreAttributeModifier2LossFixtureHashes[actorfulRestoreAttributeModifier2LossVariant],
                    GeneratedFloorActorfulRestoreAttributeModifier2LossFixtureHashes[actorfulRestoreAttributeModifier2LossVariant + 1], checked((ushort)floor));
                actorfulRestoreAttributeModifier2LossVariant += 2;
            }
        int actorfulRestoreAttributeCombinedLossVariant = 0;
        foreach (int floor in new[] { 3, 4, 5 })
            foreach (int subtype in new[] { 23, 24, 25, 26 })
            {
                CheckGeneratedFloorItemUseFixture(image,
                    $"episode-2-generated-floor-actorful-restore-attribute-active-combined-loss-level{floor}-subtype{subtype}-oracle.json.gz",
                    GeneratedFloorActorfulRestoreAttributeCombinedLossFixtureHashes[actorfulRestoreAttributeCombinedLossVariant],
                    GeneratedFloorActorfulRestoreAttributeCombinedLossFixtureHashes[actorfulRestoreAttributeCombinedLossVariant + 1], checked((ushort)floor));
                actorfulRestoreAttributeCombinedLossVariant += 2;
            }
        int actorfulPoisonVariant = 0;
        foreach (int floor in new[] { 3, 4, 5 })
            foreach ((int kind, int subtype) in new[] { (1, 11), (2, 15) })
            {
                CheckGeneratedFloorItemUseFixture(image,
                    $"episode-2-generated-floor-actorful-neutralize-poison-poisoned-level{floor}-kind{kind}-subtype{subtype}-oracle.json.gz",
                    GeneratedFloorActorfulPoisonCureFixtureHashes[actorfulPoisonVariant],
                    GeneratedFloorActorfulPoisonCureFixtureHashes[actorfulPoisonVariant + 1], checked((ushort)floor));
                actorfulPoisonVariant += 2;
            }
        CheckGeneratedFloorItemUseFixture(image, "episode-2-generated-floor-minor-healing-level4-oracle.json.gz",
            GeneratedFloorHealingLevelFourFixtureHash, GeneratedFloorHealingLevelFourResultHash, 4);
        CheckGeneratedFloorItemUseFixture(image, "episode-2-generated-floor-minor-healing-level5-oracle.json.gz",
            GeneratedFloorHealingLevelFiveFixtureHash, GeneratedFloorHealingLevelFiveResultHash, 5);
        (int Kind, int Subtype)[] healingVariants = [(1, 10), (1, 16), (1, 27), (2, 5), (2, 31)];
        for (int floor = 3; floor <= 5; floor++)
            for (int variant = 0; variant < healingVariants.Length; variant++)
            {
                (int kind, int subtype) = healingVariants[variant];
                int fixtureIndex = (floor - 3) * healingVariants.Length + variant;
                CheckGeneratedFloorItemUseFixture(image,
                    $"episode-2-generated-floor-healing-level{floor}-kind{kind}-subtype{subtype}-oracle.json.gz",
                    GeneratedFloorHealingFixtureHashes[fixtureIndex * 2], GeneratedFloorHealingFixtureHashes[fixtureIndex * 2 + 1], checked((ushort)floor));
            }

        (int Kind, int Subtype)[] healingAtOneHealth = [(1, 2), (1, 10), (1, 16), (1, 27), (2, 5), (2, 31)];
        for (int variant = 0; variant < healingAtOneHealth.Length; variant++)
        {
            (int kind, int subtype) = healingAtOneHealth[variant];
            CheckGeneratedFloorItemUseFixture(image,
                $"episode-2-generated-floor-healing-level5-kind{kind}-subtype{subtype}-health1-max10-oracle.json.gz",
                GeneratedFloorHealingOneHealthFixtureHashes[variant * 2],
                GeneratedFloorHealingOneHealthFixtureHashes[variant * 2 + 1], 5);
        }

        for (int variant = 0; variant < healingAtOneHealth.Length; variant++)
        {
            (int kind, int subtype) = healingAtOneHealth[variant];
            CheckGeneratedFloorItemUseFixture(image,
                $"episode-2-generated-floor-healing-level5-kind{kind}-subtype{subtype}-health0-max10-oracle.json.gz",
                GeneratedFloorHealingZeroHealthFixtureHashes[variant * 2],
                GeneratedFloorHealingZeroHealthFixtureHashes[variant * 2 + 1], 5);
        }

        int[] generatedFloorManaSubtypes = [12, 17, 28];
        for (int variant = 0; variant < generatedFloorManaSubtypes.Length; variant++)
        {
            int subtype = generatedFloorManaSubtypes[variant];
            CheckGeneratedFloorItemUseFixture(image,
                $"episode-2-generated-floor-mana-level5-subtype{subtype}-mana0-max5-oracle.json.gz",
                GeneratedFloorManaFixtureHashes[variant * 2], GeneratedFloorManaFixtureHashes[variant * 2 + 1], 5);
        }
        (int Subtype, int Mana)[] recoveredManaCases = [(12, 15), (17, 30), (28, 15), (12, 45)];
        for (int variant = 0; variant < recoveredManaCases.Length; variant++)
        {
            (int subtype, int mana) = recoveredManaCases[variant];
            int fixtureIndex = (generatedFloorManaSubtypes.Length + variant) * 2;
            CheckGeneratedFloorItemUseFixture(image,
                $"episode-2-generated-floor-mana-level5-subtype{subtype}-mana{mana}-max50-oracle.json.gz",
                GeneratedFloorManaFixtureHashes[fixtureIndex], GeneratedFloorManaFixtureHashes[fixtureIndex + 1], 5);
        }

        (int Kind, int Subtype)[] generatedFloorPoisonCures = [(1, 11), (2, 15)];
        for (int variant = 0; variant < generatedFloorPoisonCures.Length; variant++)
        {
            (int kind, int subtype) = generatedFloorPoisonCures[variant];
            CheckGeneratedFloorItemUseFixture(image,
                $"episode-2-generated-floor-neutralize-poison-level5-kind{kind}-subtype{subtype}-oracle.json.gz",
                GeneratedFloorPoisonCureFixtureHashes[variant * 2],
                GeneratedFloorPoisonCureFixtureHashes[variant * 2 + 1], 5);
        }

        for (int subtype = 34; subtype <= 41; subtype++)
        {
            int variant = subtype - 34;
            CheckGeneratedFloorItemUseFixture(image,
                $"episode-2-generated-floor-attribute-change-level5-subtype{subtype}-oracle.json.gz",
                GeneratedFloorAttributeChangeFixtureHashes[variant * 2],
                GeneratedFloorAttributeChangeFixtureHashes[variant * 2 + 1], 5);
        }

        for (int subtype = 23; subtype <= 26; subtype++)
        {
            int variant = subtype - 23;
            CheckGeneratedFloorItemUseFixture(image,
                $"episode-2-generated-floor-restore-attribute-level5-subtype{subtype}-oracle.json.gz",
                GeneratedFloorRestoreAttributeFixtureHashes[variant * 2],
                GeneratedFloorRestoreAttributeFixtureHashes[variant * 2 + 1], 5);
        }

        for (int floor = 3; floor <= 5; floor++)
            for (int kindIndex = 0; kindIndex < 2; kindIndex++)
            {
                string itemKind = kindIndex == 0 ? "map-quadrant" : "map-level";
                int fixtureIndex = (floor - 3) * 4 + kindIndex * 2;
                CheckGeneratedFloorItemUseFixture(image,
                    $"episode-2-generated-floor-{itemKind}-level{floor}-oracle.json.gz",
                    GeneratedFloorMapScrollFixtureHashes[fixtureIndex],
                    GeneratedFloorMapScrollFixtureHashes[fixtureIndex + 1], checked((ushort)floor));
            }

        for (int floor = 3; floor <= 5; floor++)
        {
            int fixtureIndex = (floor - 3) * 2;
            CheckGeneratedFloorItemUseFixture(image,
                $"episode-2-generated-floor-actorful-map-quadrant-level{floor}-oracle.json.gz",
                GeneratedFloorActorfulMapQuadrantFixtureHashes[fixtureIndex],
                GeneratedFloorActorfulMapQuadrantFixtureHashes[fixtureIndex + 1], checked((ushort)floor));
            CheckGeneratedFloorItemUseFixture(image,
                $"episode-2-generated-floor-actorful-map-level-level{floor}-oracle.json.gz",
                GeneratedFloorActorfulMapLevelFixtureHashes[fixtureIndex],
                GeneratedFloorActorfulMapLevelFixtureHashes[fixtureIndex + 1], checked((ushort)floor));
            CheckGeneratedFloorItemUseFixture(image,
                $"episode-2-generated-floor-actorful-spell-learning-book-level{floor}-oracle.json.gz",
                GeneratedFloorActorfulSpellBookFixtureHashes[fixtureIndex],
                GeneratedFloorActorfulSpellBookFixtureHashes[fixtureIndex + 1], checked((ushort)floor));
        }

        for (int floor = 3; floor <= 5; floor++)
            for (int kindIndex = 0; kindIndex < 2; kindIndex++)
            {
                string itemKind = kindIndex == 0 ? "object-potion" : "object-scroll";
                int fixtureIndex = (floor - 3) * 4 + kindIndex * 2;
                CheckGeneratedFloorItemUseFixture(image,
                    $"episode-2-generated-floor-{itemKind}-level{floor}-oracle.json.gz",
                    GeneratedFloorObjectDetectionFixtureHashes[fixtureIndex],
                    GeneratedFloorObjectDetectionFixtureHashes[fixtureIndex + 1], checked((ushort)floor));
            }

        for (int floor = 3; floor <= 5; floor++)
            for (int kindIndex = 0; kindIndex < 2; kindIndex++)
            {
                string itemKind = kindIndex == 0 ? "trap-potion" : "trap-scroll";
                int fixtureIndex = (floor - 3) * 4 + kindIndex * 2;
                CheckGeneratedFloorItemUseFixture(image,
                    $"episode-2-generated-floor-{itemKind}-level{floor}-oracle.json.gz",
                    GeneratedFloorTrapDetectionFixtureHashes[fixtureIndex],
                    GeneratedFloorTrapDetectionFixtureHashes[fixtureIndex + 1], checked((ushort)floor));
            }

        for (int floor = 3; floor <= 5; floor++)
            for (int kindIndex = 0; kindIndex < 2; kindIndex++)
            {
                string itemKind = kindIndex == 0 ? "monsters-potion" : "monsters-scroll";
                int fixtureIndex = (floor - 3) * 4 + kindIndex * 2;
                CheckGeneratedFloorItemUseFixture(image,
                    $"episode-2-generated-floor-{itemKind}-level{floor}-oracle.json.gz",
                    GeneratedFloorMonsterDetectionFixtureHashes[fixtureIndex],
                    GeneratedFloorMonsterDetectionFixtureHashes[fixtureIndex + 1], checked((ushort)floor));
            }
        CheckGeneratedFloorItemUseFixture(image,
            "episode-2-generated-floor-actorful-monsters-potion-level3-oracle.json.gz",
            GeneratedFloorActorfulMonsterDetectionFixtureHash, GeneratedFloorActorfulMonsterDetectionResultHash, 3);
        CheckGeneratedFloorItemUseFixture(image,
            "episode-2-generated-floor-actorful-monsters-potion-level4-oracle.json.gz",
            GeneratedFloorActorfulMonsterDetectionLevelFourFixtureHash, GeneratedFloorActorfulMonsterDetectionLevelFourResultHash, 4);
        CheckGeneratedFloorItemUseFixture(image,
            "episode-2-generated-floor-actorful-monsters-potion-level5-oracle.json.gz",
            GeneratedFloorActorfulMonsterDetectionLevelFiveFixtureHash, GeneratedFloorActorfulMonsterDetectionLevelFiveResultHash, 5);
        CheckGeneratedFloorItemUseFixture(image,
            "episode-2-generated-floor-actorful-object-potion-level3-oracle.json.gz",
            GeneratedFloorActorfulObjectDetectionLevelThreeFixtureHash, GeneratedFloorActorfulObjectDetectionLevelThreeResultHash, 3);
        CheckGeneratedFloorItemUseFixture(image,
            "episode-2-generated-floor-actorful-object-potion-level4-oracle.json.gz",
            GeneratedFloorActorfulObjectDetectionLevelFourFixtureHash, GeneratedFloorActorfulObjectDetectionLevelFourResultHash, 4);
        CheckGeneratedFloorItemUseFixture(image,
            "episode-2-generated-floor-actorful-object-potion-level5-oracle.json.gz",
            GeneratedFloorActorfulObjectDetectionLevelFiveFixtureHash, GeneratedFloorActorfulObjectDetectionLevelFiveResultHash, 5);
        CheckGeneratedFloorItemUseFixture(image,
            "episode-2-generated-floor-actorful-trap-potion-level3-oracle.json.gz",
            GeneratedFloorActorfulTrapDetectionLevelThreeFixtureHash, GeneratedFloorActorfulTrapDetectionLevelThreeResultHash, 3);
        CheckGeneratedFloorItemUseFixture(image,
            "episode-2-generated-floor-actorful-trap-potion-level4-oracle.json.gz",
            GeneratedFloorActorfulTrapDetectionLevelFourFixtureHash, GeneratedFloorActorfulTrapDetectionLevelFourResultHash, 4);
        CheckGeneratedFloorItemUseFixture(image,
            "episode-2-generated-floor-actorful-trap-potion-level5-oracle.json.gz",
            GeneratedFloorActorfulTrapDetectionLevelFiveFixtureHash, GeneratedFloorActorfulTrapDetectionLevelFiveResultHash, 5);
        CheckGeneratedFloorItemUseFixture(image,
            "episode-2-generated-floor-actorful-object-scroll-level3-oracle.json.gz",
            GeneratedFloorActorfulObjectScrollLevelThreeFixtureHash, GeneratedFloorActorfulObjectScrollLevelThreeResultHash, 3);
        CheckGeneratedFloorItemUseFixture(image,
            "episode-2-generated-floor-actorful-object-scroll-level4-oracle.json.gz",
            GeneratedFloorActorfulObjectScrollLevelFourFixtureHash, GeneratedFloorActorfulObjectScrollLevelFourResultHash, 4);
        CheckGeneratedFloorItemUseFixture(image,
            "episode-2-generated-floor-actorful-object-scroll-level5-oracle.json.gz",
            GeneratedFloorActorfulObjectScrollLevelFiveFixtureHash, GeneratedFloorActorfulObjectScrollLevelFiveResultHash, 5);
        CheckGeneratedFloorItemUseFixture(image,
            "episode-2-generated-floor-actorful-trap-scroll-level3-oracle.json.gz",
            GeneratedFloorActorfulTrapScrollLevelThreeFixtureHash, GeneratedFloorActorfulTrapScrollLevelThreeResultHash, 3);
        CheckGeneratedFloorItemUseFixture(image,
            "episode-2-generated-floor-actorful-trap-scroll-level4-oracle.json.gz",
            GeneratedFloorActorfulTrapScrollLevelFourFixtureHash, GeneratedFloorActorfulTrapScrollLevelFourResultHash, 4);
        CheckGeneratedFloorItemUseFixture(image,
            "episode-2-generated-floor-actorful-trap-scroll-level5-oracle.json.gz",
            GeneratedFloorActorfulTrapScrollLevelFiveFixtureHash, GeneratedFloorActorfulTrapScrollLevelFiveResultHash, 5);
        for (int level = 3; level <= 5; level++)
            for (int subtype = 18; subtype <= 22; subtype++)
            {
                int fixtureIndex = (level - 3) * 10 + (subtype - 18) * 2;
                CheckGeneratedFloorItemUseFixture(image,
                    $"episode-2-generated-floor-actorful-resistance-potion-level{level}-subtype{subtype}-oracle.json.gz",
                    GeneratedFloorActorfulResistanceFixtureHashes[fixtureIndex],
                    GeneratedFloorActorfulResistanceFixtureHashes[fixtureIndex + 1], checked((ushort)level));
                CheckGeneratedFloorItemUseFixture(image,
                    $"episode-2-generated-floor-actorful-resistance-potion-level{level}-subtype{subtype}-repeat-active-oracle.json.gz",
                    GeneratedFloorActorfulResistanceRepeatFixtureHashes[fixtureIndex],
                    GeneratedFloorActorfulResistanceRepeatFixtureHashes[fixtureIndex + 1], checked((ushort)level));
            }
        CheckGeneratedFloorItemUseFixture(image,
            "episode-2-generated-floor-actorful-monsters-scroll-level3-oracle.json.gz",
            GeneratedFloorActorfulMonsterScrollLevelThreeFixtureHash, GeneratedFloorActorfulMonsterScrollLevelThreeResultHash, 3);
        CheckGeneratedFloorItemUseFixture(image,
            "episode-2-generated-floor-actorful-monsters-scroll-level4-oracle.json.gz",
            GeneratedFloorActorfulMonsterScrollLevelFourFixtureHash, GeneratedFloorActorfulMonsterScrollLevelFourResultHash, 4);
        CheckGeneratedFloorItemUseFixture(image,
            "episode-2-generated-floor-actorful-monsters-scroll-level5-oracle.json.gz",
            GeneratedFloorActorfulMonsterScrollLevelFiveFixtureHash, GeneratedFloorActorfulMonsterScrollLevelFiveResultHash, 5);

        for (int floor = 3; floor <= 5; floor++)
            for (int kindIndex = 0; kindIndex < 2; kindIndex++)
            {
                string itemKind = kindIndex == 0 ? "levitation-potion" : "levitation-scroll";
                int fixtureIndex = (floor - 3) * 4 + kindIndex * 2;
                CheckGeneratedFloorItemUseFixture(image,
                    $"episode-2-generated-floor-{itemKind}-level{floor}-oracle.json.gz",
                    GeneratedFloorLevitationFixtureHashes[fixtureIndex],
                    GeneratedFloorLevitationFixtureHashes[fixtureIndex + 1], checked((ushort)floor));
            }

        for (int floor = 3; floor <= 5; floor++)
            CheckGeneratedFloorItemUseFixture(image,
                $"episode-2-generated-floor-blindness-potion-level{floor}-oracle.json.gz",
                GeneratedFloorBlindnessFixtureHashes[(floor - 3) * 2],
                GeneratedFloorBlindnessFixtureHashes[(floor - 3) * 2 + 1], checked((ushort)floor));

        for (int floor = 3; floor <= 5; floor++)
            CheckGeneratedFloorItemUseFixture(image,
                $"episode-2-generated-floor-true-sight-potion-level{floor}-oracle.json.gz",
                GeneratedFloorTrueSightFixtureHashes[(floor - 3) * 2],
                GeneratedFloorTrueSightFixtureHashes[(floor - 3) * 2 + 1], checked((ushort)floor));

        for (int floor = 3; floor <= 5; floor++)
        {
            int fixtureIndex = (floor - 3) * 2;
            CheckGeneratedFloorItemUseFixture(image,
                $"episode-2-generated-floor-invisibility-potion-level{floor}-oracle.json.gz",
                GeneratedFloorInvisibilityFixtureHashes[(floor - 3) * 2],
                GeneratedFloorInvisibilityFixtureHashes[(floor - 3) * 2 + 1], checked((ushort)floor));
            CheckGeneratedFloorItemUseFixture(image,
                $"episode-2-generated-floor-actorful-invisibility-potion-level{floor}-oracle.json.gz",
                GeneratedFloorActorfulInvisibilityFixtureHashes[fixtureIndex],
                GeneratedFloorActorfulInvisibilityFixtureHashes[fixtureIndex + 1], checked((ushort)floor));
            CheckGeneratedFloorItemUseFixture(image,
                $"episode-2-generated-floor-actorful-invisibility-potion-level{floor}-repeat-active-oracle.json.gz",
                GeneratedFloorActorfulInvisibilityRepeatFixtureHashes[fixtureIndex],
                GeneratedFloorActorfulInvisibilityRepeatFixtureHashes[fixtureIndex + 1], checked((ushort)floor));
            CheckGeneratedFloorItemUseFixture(image,
                $"episode-2-generated-floor-actorful-speed-potion-level{floor}-oracle.json.gz",
                GeneratedFloorActorfulSpeedFixtureHashes[fixtureIndex],
                GeneratedFloorActorfulSpeedFixtureHashes[fixtureIndex + 1], checked((ushort)floor));
            CheckGeneratedFloorItemUseFixture(image,
                $"episode-2-generated-floor-actorful-levitation-potion-level{floor}-repeat-active-oracle.json.gz",
                GeneratedFloorActorfulLevitationRepeatFixtureHashes[fixtureIndex],
                GeneratedFloorActorfulLevitationRepeatFixtureHashes[fixtureIndex + 1], checked((ushort)floor));
            CheckGeneratedFloorItemUseFixture(image,
                $"episode-2-generated-floor-actorful-levitation-scroll-level{floor}-oracle.json.gz",
                GeneratedFloorActorfulLevitationScrollFixtureHashes[fixtureIndex],
                GeneratedFloorActorfulLevitationScrollFixtureHashes[fixtureIndex + 1], checked((ushort)floor));
            CheckGeneratedFloorItemUseFixture(image,
                $"episode-2-generated-floor-actorful-speed-potion-level{floor}-repeat-active-oracle.json.gz",
                GeneratedFloorActorfulSpeedRepeatFixtureHashes[fixtureIndex],
                GeneratedFloorActorfulSpeedRepeatFixtureHashes[fixtureIndex + 1], checked((ushort)floor));
            CheckGeneratedFloorItemUseFixture(image,
                $"episode-2-generated-floor-actorful-speed-potion-level{floor}-repeat-active-twice-oracle.json.gz",
                GeneratedFloorActorfulSpeedRepeatTwiceFixtureHashes[fixtureIndex],
                GeneratedFloorActorfulSpeedRepeatTwiceFixtureHashes[fixtureIndex + 1], checked((ushort)floor));
            CheckGeneratedFloorItemUseFixture(image,
                $"episode-2-generated-floor-actorful-true-sight-potion-level{floor}-oracle.json.gz",
                GeneratedFloorActorfulTrueSightFixtureHashes[fixtureIndex],
                GeneratedFloorActorfulTrueSightFixtureHashes[fixtureIndex + 1], checked((ushort)floor));
            CheckGeneratedFloorItemUseFixture(image,
                $"episode-2-generated-floor-actorful-blindness-potion-level{floor}-oracle.json.gz",
                GeneratedFloorActorfulBlindnessFixtureHashes[fixtureIndex],
                GeneratedFloorActorfulBlindnessFixtureHashes[fixtureIndex + 1], checked((ushort)floor));
            CheckGeneratedFloorItemUseFixture(image,
                $"episode-2-generated-floor-actorful-blindness-potion-level{floor}-repeat-active-oracle.json.gz",
                GeneratedFloorActorfulBlindnessRepeatFixtureHashes[fixtureIndex],
                GeneratedFloorActorfulBlindnessRepeatFixtureHashes[fixtureIndex + 1], checked((ushort)floor));
            CheckGeneratedFloorItemUseFixture(image,
                $"episode-2-generated-floor-actorful-true-sight-potion-level{floor}-repeat-active-oracle.json.gz",
                GeneratedFloorActorfulTrueSightRepeatFixtureHashes[fixtureIndex],
                GeneratedFloorActorfulTrueSightRepeatFixtureHashes[fixtureIndex + 1], checked((ushort)floor));
        }

        CheckGeneratedFloorItemUseFixture(image,
            "episode-2-generated-floor-invisibility-potion-level5-repeat-active-oracle.json.gz",
            "34b0c04a15e619d5bee888bce29247f4d99f92973126621577dcdda9f714ce9c",
            "098c006bf2a07f5951e38c7cadde14bddcbe41e45b95d2987fcc42bc3d9ab09c", 5);
        CheckGeneratedFloorItemUseFixture(image,
            "episode-2-generated-floor-blindness-potion-level5-repeat-active-oracle.json.gz",
            "0fbee54a44512e0f4a6e4e211febaf03a1434d7fec0ac978d9d5167cb70ee80d",
            "da4ce85a3a1cf5e61cf7463861c3dfe5344626eb857ea28c82ccea4ac678cb76", 5);
        CheckGeneratedFloorItemUseFixture(image,
            "episode-2-generated-floor-true-sight-potion-level5-repeat-active-oracle.json.gz",
            "6d2bdda2dc025cea902e5f544961fd84ed3f1450785482e7a575124e09afcdde",
            "ab85e6e85c77bfde7d5b76445a7bddd1f30fd5ed3d38e398ad384e4fa0721981", 5);
        CheckGeneratedFloorItemUseFixture(image,
            "episode-2-generated-floor-resist-fire-potion-level3-oracle.json.gz",
            GeneratedFloorResistFireFixtureHash, GeneratedFloorResistFireResultHash, 3);
        for (int subtype = 19; subtype <= 22; subtype++)
        {
            int fixtureIndex = (subtype - 19) * 2;
            CheckGeneratedFloorItemUseFixture(image,
                $"episode-2-generated-floor-resistance-potion-level3-subtype{subtype}-oracle.json.gz",
                GeneratedFloorResistanceFixtureHashes[fixtureIndex], GeneratedFloorResistanceFixtureHashes[fixtureIndex + 1], 3);
        }
        for (int subtype = 18; subtype <= 22; subtype++)
        {
            int fixtureIndex = (subtype - 18) * 2;
            CheckGeneratedFloorItemUseFixture(image,
                $"episode-2-generated-floor-resistance-potion-level3-subtype{subtype}-repeat-active-oracle.json.gz",
                GeneratedFloorResistanceStackFixtureHashes[fixtureIndex], GeneratedFloorResistanceStackFixtureHashes[fixtureIndex + 1], 3);
        }
        for (int subtype = 18; subtype <= 22; subtype++)
        {
            int fixtureIndex = (subtype - 18) * 2;
            CheckGeneratedFloorItemUseFixture(image,
                $"episode-2-generated-floor-resistance-potion-level3-subtype{subtype}-repeat-active-twice-oracle.json.gz",
                GeneratedFloorResistanceThirdUseFixtureHashes[fixtureIndex], GeneratedFloorResistanceThirdUseFixtureHashes[fixtureIndex + 1], 3);
        }

        JsonElement detectScroll = root.GetProperty("traces")[23], detectScrollSetup = detectScroll.GetProperty("setup");
        Require(detectScroll.GetProperty("name").GetString() == "generated-detect-monsters-scroll" &&
                detectScroll.GetProperty("nativeReturn").GetInt32() == 1 &&
                detectScroll.GetProperty("statusCalls")[0][1].GetString() == "You sense monsters",
            "C2 native Detect Monsters scroll result changed.");
        foreach (string key in new[] { "factorySlice", "useSlice", "effectSlice", "knowledgeSlice", "queueSlice" })
        {
            JsonElement slice = detectScrollSetup.GetProperty(key);
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 Detect Monsters scroll {key} instruction slice changed.");
        }
        world = RestoreWorld(detectScroll.GetProperty("before"));
        handle = detectScrollSetup.GetProperty("itemHandle").GetUInt16();
        var detectScrollSession = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        Require(detectScrollSession.Snapshot().Bag.Any(item => item.Handle == handle && item.Name == "A Scroll" && item.CanUse),
            "C2 generated Detect Monsters scroll is not exposed as a usable unknown scroll.");
        EpisodeTwoItemUseResult detectScrollResult = detectScrollSession.Use(handle);
        world = detectScrollSession.World;
        expectedData = Convert.FromHexString(detectScroll.GetProperty("after").GetProperty("dataSegment").GetString()!);
        Require(detectScrollResult.Message == "You sense monsters" && detectScrollResult.State.Bag.All(item => item.Handle != handle) &&
                world.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedData.AsSpan(0x0CF2, 0x3000)) &&
                world.Player.Data.AsSpan(0x3D0A, 4).SequenceEqual(expectedData.AsSpan(0x3D0A, 4)) &&
                world.Player.Data.AsSpan(0x3D8D, 1).SequenceEqual(expectedData.AsSpan(0x3D8D, 1)) &&
                world.Player.Data.AsSpan(0x4A48, 2).SequenceEqual(expectedData.AsSpan(0x4A48, 2)) &&
                world.Player.Data.AsSpan(0x4D5C, 3).SequenceEqual(expectedData.AsSpan(0x4D5C, 3)) &&
                world.Player.Data.AsSpan(0x4F1E, 10).SequenceEqual(expectedData.AsSpan(0x4F1E, 10)) &&
                world.Player.Data.AsSpan(0x4FCA, 4).SequenceEqual(expectedData.AsSpan(0x4FCA, 4)),
            "C2 managed Detect Monsters scroll message, consumption, discovery, timer, time, calendar or RNG differs from native.");
        CompareRecords(new ItemStore(world, image).Records, detectScroll.GetProperty("after").GetProperty("allocations"));

        JsonElement phaseDoor = root.GetProperty("traces")[24], phaseDoorSetup = phaseDoor.GetProperty("setup");
        Require(phaseDoor.GetProperty("name").GetString() == "generated-phase-door-scroll" &&
                phaseDoor.GetProperty("nativeReturn").GetInt32() == 0 && phaseDoor.GetProperty("statusCalls").GetArrayLength() == 0 &&
                phaseDoorSetup.GetProperty("factorySubtype").GetInt32() == 6 && phaseDoorSetup.GetProperty("factoryKind").GetInt32() == 2 &&
                phaseDoorSetup.GetProperty("randomSeed").GetInt32() == 1 && phaseDoorSetup.GetProperty("actorFlags").GetInt32() == 0x0202 &&
                phaseDoorSetup.GetProperty("viewportWidth").GetInt32() == 12 && phaseDoorSetup.GetProperty("viewportHeight").GetInt32() == 10 &&
                phaseDoorSetup.GetProperty("viewportLeft").GetInt32() == 5 && phaseDoorSetup.GetProperty("viewportTop").GetInt32() == 15,
            "C2 native room-marked Phase Door scroll result or viewport setup changed.");
        foreach (string key in new[] { "factorySlice", "useSlice", "dispatchSlice", "phaseDoorSlice", "destinationSlice", "knowledgeSlice", "queueSlice" })
        {
            JsonElement slice = phaseDoorSetup.GetProperty(key);
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 Phase Door {key} instruction slice changed.");
        }
        world = RestoreWorld(phaseDoor.GetProperty("before"));
        byte[] phaseDoorBeforeData = world.Player.Data;
        Require(ItemStore.Word(phaseDoorBeforeData, 0x4A64) == 12 && ItemStore.Word(phaseDoorBeforeData, 0x4E6E) == 10 &&
                ItemStore.Word(phaseDoorBeforeData, 0x3D92) == 5 && ItemStore.Word(phaseDoorBeforeData, 0x4CEE) == 15 &&
                ItemStore.Word(phaseDoorBeforeData, 0x4EE4) == 17 && ItemStore.Word(phaseDoorBeforeData, 0x3D06) == 25,
            "C2 native Phase Door scroll fixture viewport bounds disagree with setup.");
        handle = phaseDoorSetup.GetProperty("itemHandle").GetUInt16();
        var phaseDoorSession = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        var phaseDoorBefore = phaseDoorSession.Snapshot();
        Require(phaseDoorBefore.Bag.Any(item => item.Handle == handle && item.Name == "A Scroll" && item.CanUse),
            "C2 generated Phase Door scroll is not exposed as a usable scroll.");
        EpisodeTwoItemUseResult phaseDoorResult = phaseDoorSession.Use(handle);
        world = phaseDoorSession.World;
        expectedData = Convert.FromHexString(phaseDoor.GetProperty("after").GetProperty("dataSegment").GetString()!);
        int phaseDoorCell = 0x0CF2 + (expectedData[0x4E22] * 64 + expectedData[0x4E23]) * 3;
        bool phaseDoorMatches = expectedData[0x4E23] == 2 && expectedData[0x4E22] == 14 &&
                (expectedData[phaseDoorCell + 1] & 0x20) != 0 && (expectedData[phaseDoorCell + 1] & 0x08) == 0 &&
                phaseDoorResult.Message.Length == 0 && phaseDoorResult.State.Bag.All(item => item.Handle != handle) &&
                phaseDoorResult.State.X == expectedData[0x4E23] && phaseDoorResult.State.Y == expectedData[0x4E22] &&
                phaseDoorResult.State.Clock - phaseDoorBefore.Clock == 100 &&
                world.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedData.AsSpan(0x0CF2, 0x3000)) &&
                world.Player.Data.AsSpan(0x3D0A, 1).SequenceEqual(expectedData.AsSpan(0x3D0A, 1)) &&
                world.Player.Data[0x3D8C] == expectedData[0x3D8C] &&
                world.Player.Data.AsSpan(0x4D5C, 3).SequenceEqual(expectedData.AsSpan(0x4D5C, 3)) &&
                world.Player.Data.AsSpan(0x4E22, 4).SequenceEqual(expectedData.AsSpan(0x4E22, 4)) &&
                world.Player.Data.AsSpan(0x4A64, 2).SequenceEqual(expectedData.AsSpan(0x4A64, 2)) &&
                world.Player.Data.AsSpan(0x4E6E, 2).SequenceEqual(expectedData.AsSpan(0x4E6E, 2)) &&
                new[] { 0x3D92, 0x4EE4, 0x4CEE, 0x3D06 }.All(offset =>
                    ItemStore.Word(world.Player.Data, offset) == ItemStore.Word(expectedData, offset)) &&
                world.Player.Data.AsSpan(0x4FCA, 4).SequenceEqual(expectedData.AsSpan(0x4FCA, 4));
        Require(phaseDoorMatches,
            "C2 managed Phase Door position, viewport, map reveal, identification, time, RNG or consumption differs from native.");
        CompareRecords(new ItemStore(world, image).Records, phaseDoor.GetProperty("after").GetProperty("allocations"));

        JsonElement detectObjectsScroll = root.GetProperty("traces")[25], detectObjectsScrollSetup = detectObjectsScroll.GetProperty("setup");
        Require(detectObjectsScroll.GetProperty("name").GetString() == "generated-detect-objects-scroll" &&
                detectObjectsScroll.GetProperty("nativeReturn").GetInt32() == 1 &&
                detectObjectsScroll.GetProperty("statusCalls")[0][1].GetString() == "You sense objects" &&
                detectObjectsScrollSetup.GetProperty("factorySubtype").GetInt32() == 7 &&
                detectObjectsScrollSetup.GetProperty("factoryKind").GetInt32() == 2,
            "C2 native Detect Objects scroll result changed.");
        foreach (string key in new[] { "factorySlice", "useSlice", "effectSlice", "objectScanSlice", "knowledgeSlice", "queueSlice" })
        {
            JsonElement slice = detectObjectsScrollSetup.GetProperty(key);
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 Detect Objects scroll {key} instruction slice changed.");
        }
        world = RestoreWorld(detectObjectsScroll.GetProperty("before"));
        handle = detectObjectsScrollSetup.GetProperty("itemHandle").GetUInt16();
        var detectObjectsScrollSession = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        var detectObjectsScrollBefore = detectObjectsScrollSession.Snapshot();
        Require(detectObjectsScrollBefore.Bag.Any(item => item.Handle == handle && item.Name == "A Scroll" && item.CanUse),
            "C2 generated Detect Objects scroll is not exposed as a usable scroll.");
        EpisodeTwoItemUseResult detectObjectsScrollResult = detectObjectsScrollSession.Use(handle);
        world = detectObjectsScrollSession.World;
        expectedData = Convert.FromHexString(detectObjectsScroll.GetProperty("after").GetProperty("dataSegment").GetString()!);
        Require(detectObjectsScrollResult.Message == "You sense objects" && detectObjectsScrollResult.State.Bag.All(item => item.Handle != handle) &&
                detectObjectsScrollResult.State.Clock - detectObjectsScrollBefore.Clock == 100 &&
                world.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedData.AsSpan(0x0CF2, 0x3000)) &&
                world.Player.Data.AsSpan(0x3D0A, 1).SequenceEqual(expectedData.AsSpan(0x3D0A, 1)) &&
                world.Player.Data[0x3D8C] == expectedData[0x3D8C] &&
                world.Player.Data.AsSpan(0x4D5C, 3).SequenceEqual(expectedData.AsSpan(0x4D5C, 3)) &&
                world.Player.Data.AsSpan(0x4FCA, 4).SequenceEqual(expectedData.AsSpan(0x4FCA, 4)),
            "C2 managed Detect Objects scroll scan, identification, time, RNG or consumption differs from native.");
        CompareRecords(new ItemStore(world, image).Records, detectObjectsScroll.GetProperty("after").GetProperty("allocations"));

        for (int index = 26; index < 29; index++)
        {
            JsonElement traps = root.GetProperty("traces")[index], trapsSetup = traps.GetProperty("setup");
            bool farCase = index != 26, potion = index == 28;
            string traceName = index switch
            {
                26 => "generated-detect-traps-scroll",
                27 => "generated-detect-traps-scroll-near-and-far",
                _ => "generated-detect-traps-potion-near-and-far"
            };
            Require(traps.GetProperty("name").GetString() == traceName &&
                    traps.GetProperty("nativeReturn").GetInt32() == 1 &&
                    traps.GetProperty("statusCalls")[0][1].GetString() == "You sense traps" &&
                    trapsSetup.GetProperty("factorySubtype").GetInt32() == (potion ? 8 : 9) &&
                    trapsSetup.GetProperty("factoryKind").GetInt32() == (potion ? 1 : 2),
                "C2 native Detect Traps consumable result changed.");
            string[] sliceKeys = potion
                ? ["factorySlice", "useSlice", "effectSlice", "trapScanSlice", "distanceSlice", "categorySlice", "knowledgeSlice", "queueSlice"]
                : ["factorySlice", "useSlice", "effectSlice", "dispatchSlice", "trapScanSlice", "distanceSlice", "categorySlice", "knowledgeSlice", "queueSlice"];
            foreach (string key in sliceKeys)
            {
                JsonElement slice = trapsSetup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 Detect Traps scroll {key} instruction slice changed.");
            }
            world = RestoreWorld(traps.GetProperty("before"));
            handle = trapsSetup.GetProperty("itemHandle").GetUInt16();
            var trapsSession = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
            var trapsBefore = trapsSession.Snapshot();
            Require(trapsBefore.Bag.Any(item => item.Handle == handle && item.Name == (potion ? "A Potion" : "A Scroll") && item.CanUse),
                $"C2 generated Detect Traps {(potion ? "potion" : "scroll")} is not exposed as usable.");
            EpisodeTwoItemUseResult trapsResult = trapsSession.Use(handle);
            world = trapsSession.World;
            expectedData = Convert.FromHexString(traps.GetProperty("after").GetProperty("dataSegment").GetString()!);
            Require(trapsResult.Message == "You sense traps" && trapsResult.State.Bag.All(item => item.Handle != handle) &&
                    trapsResult.State.Clock - trapsBefore.Clock == 100 &&
                    world.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedData.AsSpan(0x0CF2, 0x3000)) &&
                    world.Player.Data[0x3D8D] == expectedData[0x3D8D] &&
                    world.Player.Data.AsSpan(0x3D0A, 1).SequenceEqual(expectedData.AsSpan(0x3D0A, 1)) &&
                    world.Player.Data.AsSpan(0x4D5C, 3).SequenceEqual(expectedData.AsSpan(0x4D5C, 3)) &&
                    world.Player.Data.AsSpan(0x4FCA, 4).SequenceEqual(expectedData.AsSpan(0x4FCA, 4)),
                $"C2 managed Detect Traps {(potion ? "potion" : "scroll")} {(farCase ? "far-cell RNG" : "ordinary map")}, visibility, identification, time or consumption differs from native.");
            if (farCase)
                Require(world.Player.Data.AsSpan(0x4FCA, 4).SequenceEqual(Convert.FromHexString("fed06db7")),
                    "C2 native distant-trap scan no longer advances its exact seeded RNG state.");
            CompareRecords(new ItemStore(world, image).Records, traps.GetProperty("after").GetProperty("allocations"));
        }

        for (int index = 46; index < 48; index++)
        {
            JsonElement poisonTrace = root.GetProperty("traces")[index], poisonTraceSetup = poisonTrace.GetProperty("setup");
            byte subtype = index == 46 ? (byte)11 : (byte)15, kind = index == 46 ? (byte)1 : (byte)2;
            string label = kind == 1 ? "potion" : "scroll";
            Require(poisonTrace.GetProperty("name").GetString() == $"generated-neutralize-poison-{label}" &&
                    poisonTrace.GetProperty("nativeReturn").GetInt32() == 1 &&
                    poisonTrace.GetProperty("statusCalls")[0][1].GetString() == EpisodeTwoItemUseRules.NeutralizePoisonMessage &&
                    poisonTraceSetup.GetProperty("factorySubtype").GetByte() == subtype &&
                    poisonTraceSetup.GetProperty("factoryKind").GetByte() == kind,
                $"C2 native Neutralize Poison {label} result changed.");
            foreach (string key in new[] { "factorySlice", "useSlice", "effectSlice", "queueSlice" })
            {
                JsonElement slice = poisonTraceSetup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 Neutralize Poison {label} {key} instruction slice changed.");
            }
            RecoveredEpisodeTwoStartWorld tracePoisonWorld = RestoreWorld(poisonTrace.GetProperty("before"));
            ushort tracePoisonHandle = poisonTraceSetup.GetProperty("itemHandle").GetUInt16();
            var tracePoisonSession = new EpisodeTwoStartSession(image, tracePoisonWorld, importedPartOne: false, showPartOneStory: false);
            var poisonBefore = tracePoisonSession.Snapshot();
            Require(poisonBefore.Bag.Any(item => item.Handle == tracePoisonHandle && item.Name == (kind == 1 ? "A Potion" : "A Scroll") && item.CanUse),
                $"C2 Neutralize Poison {label} is not exposed as a usable unknown item.");
            EpisodeTwoItemUseResult poisonResult = tracePoisonSession.Use(tracePoisonHandle);
            tracePoisonWorld = tracePoisonSession.World;
            expectedData = Convert.FromHexString(poisonTrace.GetProperty("after").GetProperty("dataSegment").GetString()!);
            Require(poisonResult.Message == EpisodeTwoItemUseRules.NeutralizePoisonMessage && poisonResult.State.Bag.All(item => item.Handle != tracePoisonHandle) &&
                    poisonResult.State.Clock - poisonBefore.Clock == 100 &&
                    tracePoisonWorld.Player.Data.AsSpan(0x3D0A, 4).SequenceEqual(expectedData.AsSpan(0x3D0A, 4)) &&
                    tracePoisonWorld.Player.Data.AsSpan(0x3D7C, 2).SequenceEqual(expectedData.AsSpan(0x3D7C, 2)) &&
                    tracePoisonWorld.Player.Data.AsSpan(0x4D5C, 3).SequenceEqual(expectedData.AsSpan(0x4D5C, 3)) &&
                    tracePoisonWorld.Player.Data.AsSpan(0x4FCA, 4).SequenceEqual(expectedData.AsSpan(0x4FCA, 4)),
                $"C2 Neutralize Poison {label} message, discovery, time, RNG or consumption differs from native.");
            if (kind == 1)
            {
                ushort[] queueHandles = poisonTraceSetup.GetProperty("poisonQueueHandles").EnumerateArray().Select(value => value.GetUInt16()).ToArray();
                Require(queueHandles.Length == 2 && !queueHandles.Any(tracePoisonWorld.Player.Items.ContainsKey) &&
                        tracePoisonWorld.Player.Data.AsSpan(0x40C, 4).SequenceEqual(expectedData.AsSpan(0x40C, 4)),
                    "C2 Neutralize Poison did not clear and release both active type32 lists.");
            }
            CompareRecords(new ItemStore(tracePoisonWorld, image).Records, poisonTrace.GetProperty("after").GetProperty("allocations"));
        }

        JsonElement poison = root.GetProperty("traces")[46];
        JsonElement poisonSetup = poison.GetProperty("setup");
        RecoveredEpisodeTwoStartWorld unsupportedPoisonWorld = RestoreWorld(poison.GetProperty("before"));
        ushort poisonHandle = poisonSetup.GetProperty("itemHandle").GetUInt16();
        ushort unsupportedQueue = checked((ushort)(unsupportedPoisonWorld.Player.Items.Keys.Max() + 2));
        var unsupportedPoisonItems = unsupportedPoisonWorld.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
        unsupportedPoisonItems[unsupportedQueue] = TimedEffectRules.Write([new(5, 99, 0, 0, 0)], 1);
        unsupportedPoisonWorld = unsupportedPoisonWorld with
        {
            Player = unsupportedPoisonWorld.Player with { Items = unsupportedPoisonItems }
        };
        ItemStore.Put(unsupportedPoisonWorld.Player.Data, 0x40C, unsupportedQueue);
        byte[] unsupportedPoisonData = unsupportedPoisonWorld.Player.Data.ToArray();
        var unsupportedPoisonRecords = new ItemStore(unsupportedPoisonWorld, image).Records
            .ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        bool unsupportedPoisonRefused = false;
        try { _ = new EpisodeTwoStartSession(image, unsupportedPoisonWorld, importedPartOne: false, showPartOneStory: false).Use(poisonHandle); }
        catch (NotSupportedException ex) when (ex.Message.Contains("additional effect integration", StringComparison.Ordinal)) { unsupportedPoisonRefused = true; }
        var unchangedPoisonRecords = new ItemStore(unsupportedPoisonWorld, image).Records;
        Require(unsupportedPoisonRefused && unsupportedPoisonWorld.Player.Data.AsSpan().SequenceEqual(unsupportedPoisonData) &&
                unsupportedPoisonRecords.Count == unchangedPoisonRecords.Count &&
                unsupportedPoisonRecords.All(pair => unchangedPoisonRecords.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)),
            "C2 Neutralize Poison did not refuse an unknown timed effect before mutation.");

        RecoveredEpisodeTwoStartWorld refusedWorld = RestoreWorld(trace.GetProperty("before"));
        ushort refusedHandle = setup.GetProperty("itemHandle").GetUInt16();
        ushort refusedBag = new ItemStore(refusedWorld, image).PlayerSlot(13);
        refusedWorld.Player.Items[refusedHandle][2] ^= 1;
        byte[] refusedData = refusedWorld.Player.Data.ToArray();
        var refusedRecords = new ItemStore(refusedWorld, image).Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        bool refused = false;
        try { _ = new EpisodeTwoStartSession(image, refusedWorld, importedPartOne: false, showPartOneStory: false).Use(refusedHandle); }
        catch (NotSupportedException ex) when (ex.Message.Contains("C2 item use is not recovered for this item", StringComparison.Ordinal)) { refused = true; }
        var unchanged = new ItemStore(refusedWorld, image).Records;
        Require(refused && refusedBag != 0 && refusedWorld.Player.Data.AsSpan().SequenceEqual(refusedData) &&
                unchanged.Count == refusedRecords.Count && refusedRecords.All(pair => unchanged.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)),
            "Unsupported C2 item use did not refuse without changing the world.");
        Console.WriteLine("PASS C2 Identify, Remove Curse, Heal Minor Wounds, Heal Medium Wounds, Heal Major Wounds, Healing, Shield, Resist Fire/Cold/Lightning/Acid/Fear, Levitation and Teleport spell casts match native (48 seed/view traces each); Create Traps replays four native type-two casts and two native level-two type-three no-trap casts; other descriptors and synthetic no-floor paths remain guarded; Phase Door matches384 casts across seeds1–128. Also covers overdraw cancel/debit/Constitution-loss branches, Detect Objects, Detect Monsters, Detect Traps, Neutralize Poison and the Scroll of Teleport selector-6 target/cancel path; pending save/restore remains gated. All six healing items and three mana potion subtypes replay on the captured actorful level-three, level-four and level-five sources; other actorful consumable states remain guarded.");
    }

    static void CheckClairvoyanceTargetFixture(NeImage image, JsonElement root)
    {
        JsonElement scroll = root.GetProperty("traces").EnumerateArray()
            .Single(item => item.GetProperty("name").GetString() == "generated-teleport-scroll");
        JsonElement trace = root.GetProperty("traces").EnumerateArray()
            .Single(item => item.GetProperty("name").GetString() == "generated-teleport-scroll-target");
        JsonElement scrollSetup = scroll.GetProperty("setup");
        RecoveredEpisodeTwoStartWorld world = RestoreWorld(scroll.GetProperty("before"));
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        ushort handle = scrollSetup.GetProperty("itemHandle").GetUInt16();
        EpisodeTwoItemUseResult pending = session.Use(handle);
        byte[] pendingExpected = Convert.FromHexString(scroll.GetProperty("after").GetProperty("dataSegment").GetString()!);
        Require(pending.Message == "Command Pending: Magic Spell..." && pending.State.Targeting == "clairvoyance" &&
                pending.State.Bag.All(item => item.Handle != handle) && session.World.Player.Data.AsSpan(0, 0x5000).SequenceEqual(pendingExpected.AsSpan(0, 0x5000)),
            "C2 Scroll of Teleport pending target differs from native item use.");
        CompareRecords(new ItemStore(session.World, image).Records, scroll.GetProperty("after").GetProperty("allocations"));
        byte[] unsaved = session.World.Player.Data.ToArray();
        bool saveRefused = false;
        try { _ = session.EncodeApplicationSave(); } catch (NotSupportedException) { saveRefused = true; }
        Require(saveRefused && session.World.Player.Data.AsSpan().SequenceEqual(unsaved),
            "C2 pending Scroll of Teleport target did not refuse saving without mutation.");

        JsonElement setup = trace.GetProperty("setup");
        Require(trace.GetProperty("nativeReturn").GetInt32() == 1 && setup.GetProperty("pendingSpell").GetInt32() == 6 &&
                trace.GetProperty("statusCalls")[0][1].GetString() == "You feel clairvoyant!" &&
                setup.GetProperty("cursorPosition")[0].GetInt32() == 16 && setup.GetProperty("cursorPosition")[1].GetInt32() == 16,
            "C2 Scroll of Teleport target fixture no longer follows native selector 6 at the captured cursor.");
        foreach (string key in new[] { "targetSlice", "cursorConversionSlice", "clairvoyanceSlice", "targetEffectSlice" })
        {
            JsonElement slice = setup.GetProperty(key);
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 Clairvoyance {key} instruction slice changed.");
        }
        byte[] before = Convert.FromHexString(trace.GetProperty("before").GetProperty("dataSegment").GetString()!);
        byte[] expected = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
        EpisodeTwoClairvoyanceRules.Reveal(before.AsSpan(0x0CF2, 0x3000), 25, 25, new(0, 0), image.Data(image.Segments[17]));
        Require(before.AsSpan(0x0CF2, 0x3000).SequenceEqual(expected.AsSpan(0x0CF2, 0x3000)),
            "C2 Scroll of Teleport target's native selector-6 reveal differs.");
        EpisodeTwoItemUseResult completed = session.CompleteClairvoyanceTarget(0, 0);
        Require(completed.Message == "You feel clairvoyant!" && completed.State.Targeting is null &&
                session.World.Player.Data.AsSpan(0, 0x5000).SequenceEqual(expected.AsSpan(0, 0x5000)),
            "C2 Scroll of Teleport target completion differs from the native effect, clock or pending fields.");
        CompareRecords(new ItemStore(session.World, image).Records, trace.GetProperty("after").GetProperty("allocations"));

        JsonElement cancel = root.GetProperty("traces").EnumerateArray()
            .Single(item => item.GetProperty("name").GetString() == "generated-teleport-scroll-cancel");
        JsonElement cancelSlice = cancel.GetProperty("setup").GetProperty("cancelSlice");
        byte[] cancelCode = image.Data(image.Segments[cancelSlice.GetProperty("segmentIndex").GetInt32()]);
        int cancelOffset = cancelSlice.GetProperty("offset").GetInt32(), cancelLength = cancelSlice.GetProperty("length").GetInt32();
        Require(cancel.GetProperty("statusCalls")[0][1].GetString() == "Command Aborted." &&
                Convert.ToHexStringLower(SHA256.HashData(cancelCode.AsSpan(cancelOffset, cancelLength))) == cancelSlice.GetProperty("sha256").GetString(),
            "C2 native Scroll of Teleport cancellation instruction or message changed.");
        RecoveredEpisodeTwoStartWorld cancelWorld = RestoreWorld(scroll.GetProperty("before"));
        var cancelSession = new EpisodeTwoStartSession(image, cancelWorld, importedPartOne: false, showPartOneStory: false);
        _ = cancelSession.Use(handle);
        EpisodeTwoItemUseResult cancelled = cancelSession.CancelClairvoyanceTarget();
        byte[] cancelExpected = Convert.FromHexString(cancel.GetProperty("after").GetProperty("dataSegment").GetString()!);
        Require(cancelled.Message == "Command Aborted." && cancelled.State.Targeting is null &&
                cancelSession.World.Player.Data.AsSpan(0, 0x5000).SequenceEqual(cancelExpected.AsSpan(0, 0x5000)),
            "C2 managed Scroll of Teleport cancellation differs from native state or time.");
        CompareRecords(new ItemStore(cancelSession.World, image).Records, cancel.GetProperty("after").GetProperty("allocations"));
    }

    static void CheckGeneratedTeleportScrollUseFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-generated-teleport-scroll-oracle.json.gz"));
        using var file = File.OpenRead(path);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip);
        JsonElement trace = fixture.RootElement;
        JsonElement setup = trace.GetProperty("setup");
        Require(trace.GetProperty("resultSha256").GetString() == GeneratedTeleportScrollUseResultHash &&
                setup.GetProperty("sourceSha256").GetString() == "315a7cae74caa6a5999eb53d521397f5a588aebe5ad5556857dcc0f1e6cd3181" &&
                setup.GetProperty("level").GetInt32() == 3 && trace.GetProperty("nativeReturn").GetInt32() == 100 &&
                trace.GetProperty("statusCalls")[0][1].GetString() == "Command Pending: Magic Spell...",
            "C2 generated-floor Scroll of Teleport fixture identity changed.");
        foreach (string key in new[] { "factorySlice", "useSlice" })
        {
            JsonElement slice = setup.GetProperty(key);
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 generated-floor Scroll of Teleport {key} instruction slice changed.");
        }

        RecoveredEpisodeTwoStartWorld world = RestoreWorld(trace.GetProperty("before"));
        Require(ItemStore.Word(world.Player.Data, 0x0096) == 3 && world.Width == 48 && world.Height == 48 &&
                world.Player.Data[0x4FCE] == 0,
            "C2 generated-floor Scroll of Teleport source is not the captured level-three active session.");
        ushort handle = setup.GetProperty("itemHandle").GetUInt16();
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        EpisodeTwoItemUseResult pending = session.Use(handle);
        world = session.World;
        byte[] expected = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
        int difference = world.Player.Data.AsSpan(0, 0x5000).IndexOfAnyExcept(expected.AsSpan(0, 0x5000));
        bool stateMatches = pending.Message == "Command Pending: Magic Spell..." && pending.State.Targeting == "clairvoyance" &&
                pending.State.Bag.All(item => item.Handle != handle) &&
                world.Player.Data.AsSpan(0, 0x5000).SequenceEqual(expected.AsSpan(0, 0x5000)) &&
                ItemStore.Word(expected, 0x0098) == 6 && ItemStore.Word(expected, 0x0238) == 0x29 &&
                ItemStore.Word(expected, 0x074E) == 6 &&
                ItemStore.Read32(world.Player.Data, 0x3D0A) == ItemStore.Read32(Convert.FromHexString(
                    trace.GetProperty("before").GetProperty("dataSegment").GetString()!), 0x3D0A);
        Require(stateMatches, $"C2 generated-floor Scroll of Teleport pending target differs from native item use: message={pending.Message}, targeting={pending.State.Targeting}, itemRetained={pending.State.Bag.Any(item => item.Handle == handle)}, dataOffset=0x{difference:x}, pending={ItemStore.Word(world.Player.Data, 0x0098):x4}/{ItemStore.Word(world.Player.Data, 0x0238):x4}/{ItemStore.Word(world.Player.Data, 0x074E):x4}.");
        CompareRecords(new ItemStore(world, image).Records, trace.GetProperty("after").GetProperty("allocations"));

        JsonElement target = trace.GetProperty("target");
        JsonElement targetSetup = target.GetProperty("setup");
        Require(target.GetProperty("resultSha256").GetString() == GeneratedTeleportScrollTargetResultHash &&
                target.GetProperty("nativeReturn").GetInt32() == 1 &&
                target.GetProperty("statusCalls")[0][1].GetString() == "You feel clairvoyant!",
            "C2 generated-floor Scroll of Teleport target fixture identity changed.");
        foreach (string key in new[] { "targetSlice", "cursorConversionSlice", "clairvoyanceSlice", "targetEffectSlice" })
        {
            JsonElement slice = targetSetup.GetProperty(key);
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 generated-floor Scroll of Teleport {key} instruction slice changed.");
        }
        EpisodeTwoItemUseResult completed = session.CompleteClairvoyanceTarget(0, 0);
        world = session.World;
        byte[] targetExpected = Convert.FromHexString(target.GetProperty("after").GetProperty("dataSegment").GetString()!);
        Require(completed.Messages.SequenceEqual(target.GetProperty("statusCalls").EnumerateArray()
                    .Select(call => call[1].GetString()!)) && completed.State.Targeting is null &&
                world.Player.Data.AsSpan(0, 0x5000).SequenceEqual(targetExpected.AsSpan(0, 0x5000)),
            "C2 generated-floor Scroll of Teleport target completion differs from native viewport, scheduler or reveal state.");
        CompareRecords(new ItemStore(world, image).Records, target.GetProperty("after").GetProperty("allocations"));

        foreach (JsonElement additional in trace.GetProperty("additionalLevels").EnumerateArray())
        {
            ushort level = additional.GetProperty("setup").GetProperty("level").GetUInt16();
            CheckGeneratedTeleportScrollAdditionalTrace(image, additional, level switch
            {
                4 => "f66c7064fc89f2e3c17dfe2435cc9db184d1cfc16be5488aec6882d2c9dd9afe",
                5 => "ff90c10ecf623431be85d93b1b2264c44e01e9b98a3b5c1a2afcd59cc07000de",
                _ => throw new InvalidDataException($"Unexpected additional teleport fixture level {level}.")
            }, level switch
            {
                4 => GeneratedLevelFourTeleportUseHash,
                5 => GeneratedLevelFiveTeleportUseHash,
                _ => throw new InvalidDataException($"Unexpected additional teleport fixture level {level}.")
            }, level switch
            {
                4 => GeneratedLevelFourTeleportTargetHash,
                5 => GeneratedLevelFiveTeleportTargetHash,
                _ => throw new InvalidDataException($"Unexpected additional teleport fixture level {level}.")
            });
        }
    }

    static void CheckGeneratedTeleportScrollAdditionalTrace(NeImage image, JsonElement trace,
        string sourceHash, string useHash, string targetHash)
    {
        JsonElement setup = trace.GetProperty("setup"), target = trace.GetProperty("target");
        int level = setup.GetProperty("level").GetInt32();
        string[] targetMessages = level == 4
            ? ["You feel clairvoyant!", "The Manticore attacks you 6 times and tailspikes hit you 4 times!"]
            : ["You feel clairvoyant!"];
        Require(trace.GetProperty("resultSha256").GetString() == useHash &&
                setup.GetProperty("sourceSha256").GetString() == sourceHash &&
                trace.GetProperty("nativeReturn").GetInt32() == 100 &&
                trace.GetProperty("statusCalls")[0][1].GetString() == "Command Pending: Magic Spell..." &&
                target.GetProperty("resultSha256").GetString() == targetHash &&
                target.GetProperty("nativeReturn").GetInt32() == (level == 4 ? 0 : 1) &&
                target.GetProperty("statusCalls").EnumerateArray().Select(call => call[1].GetString())
                    .SequenceEqual(targetMessages) &&
                target.GetProperty("setup").GetProperty("viewport")[2].GetInt32() == 24 + 8 * level,
            $"C2 generated level {level} Scroll of Teleport fixture identity changed.");
        foreach (JsonElement slice in new[] { setup.GetProperty("factorySlice"), setup.GetProperty("useSlice"),
                     target.GetProperty("setup").GetProperty("targetSlice"),
                     target.GetProperty("setup").GetProperty("cursorConversionSlice"),
                     target.GetProperty("setup").GetProperty("clairvoyanceSlice"),
                     target.GetProperty("setup").GetProperty("targetEffectSlice") })
        {
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 generated level {level} Scroll of Teleport native instruction slice changed.");
        }
        if (level == 4)
        {
            JsonElement actorTrace = target.GetProperty("actorTrace");
            JsonElement[] handlers = actorTrace.GetProperty("handlerCalls").EnumerateArray().ToArray();
            Require(handlers[^1].GetProperty("handler").GetString() == "dispatch" &&
                    handlers[^1].GetProperty("species").GetInt32() == 97 &&
                    actorTrace.GetProperty("branchCalls").EnumerateArray()
                        .Any(call => call.GetProperty("routine").GetString() == "4204" &&
                                     call.GetProperty("species").GetInt32() == 97) &&
                    actorTrace.GetProperty("randomCalls").EnumerateArray()
                        .Where(call => call.GetProperty("species").GetInt32() == 97)
                        .Select(call => call.GetProperty("bound").GetInt32())
                        .SequenceEqual(new[] { 2, 3, 100, 6, 100, 6, 100, 6, 100, 100, 6 }),
                "C2 level-four native scheduler no longer reaches the captured species97 dispatcher and attack draws.");
        }
        if (level is 4 or 5)
        {
            RecoveredEpisodeTwoStartWorld world = RestoreWorld(trace.GetProperty("before"));
            int dimension = 24 + 8 * level;
            Require(ItemStore.Word(world.Player.Data, 0x0096) == level && world.Width == dimension && world.Height == dimension &&
                    world.Player.Data[0x4FCE] == 0,
                $"C2 generated-floor level-{level} Scroll of Teleport source is not the captured active dungeon state.");
            var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
            EpisodeTwoItemUseResult used = session.Use(setup.GetProperty("itemHandle").GetUInt16());
            world = session.World;
            byte[] useExpected = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
            Require(used.Message == "Command Pending: Magic Spell..." && used.State.Targeting == "clairvoyance" &&
                    world.Player.Data.AsSpan(0, 0x5000).SequenceEqual(useExpected.AsSpan(0, 0x5000)),
                $"C2 generated-floor level-{level} Scroll of Teleport item use differs from native.");
            CompareRecords(new ItemStore(world, image).Records, trace.GetProperty("after").GetProperty("allocations"));
            EpisodeTwoItemUseResult completed = session.CompleteClairvoyanceTarget(0, 0);
            world = session.World;
            byte[] targetExpected = Convert.FromHexString(target.GetProperty("after").GetProperty("dataSegment").GetString()!);
            bool messagesMatch = completed.Messages.SequenceEqual(targetMessages);
            int targetOffset = world.Player.Data.AsSpan(0, 0x5000).IndexOfAnyExcept(targetExpected.AsSpan(0, 0x5000));
            string manticore = string.Join(",", new ItemStore(world, image).Records.Values
                .Where(record => record.Length >= 32 && record[1] == 97)
                .Select(record => Convert.ToHexString(record)));
            Require(messagesMatch && completed.State.Targeting is null && targetOffset < 0,
                $"C2 generated-floor level-{level} Scroll of Teleport target differs from native: messages={string.Join("|", completed.Messages)}, targetOffset=0x{targetOffset:x}, rng={ItemStore.Read32(world.Player.Data, 0x4fca):x8}/{ItemStore.Read32(targetExpected, 0x4fca):x8}, manticore={manticore}.");
            CompareRecords(new ItemStore(world, image).Records, target.GetProperty("after").GetProperty("allocations"));
        }
    }

    static void CheckDetectObjectsSpellCastFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-detect-objects-spell-cast-oracle.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == DetectObjectsSpellCastResultHash &&
                root.GetProperty("traces").GetArrayLength() == 1,
            "C2 Detect Objects spell-cast fixture identity changed.");
        JsonElement trace = root.GetProperty("traces")[0], setup = trace.GetProperty("setup");
        foreach (string key in new[] { "learningSlice", "castSlice", "effectDispatcherSlice", "objectScanSlice", "animationSlice" })
        {
            JsonElement slice = setup.GetProperty(key);
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 native Detect Objects {key} instruction slice changed.");
        }
        Require(trace.GetProperty("nativeReturn").GetInt32() == 0 &&
                trace.GetProperty("statusCalls")[0][1].GetString() == "You sense objects" &&
                setup.GetProperty("spellIndex").GetInt32() == 1 && setup.GetProperty("manaCost").GetInt32() == 1 &&
                setup.GetProperty("castingTime").GetInt32() == 300 &&
                setup.GetProperty("changedCells").GetArrayLength() == 2,
            "C2 native Detect Objects spell cast changed.");

        RecoveredEpisodeTwoStartWorld world = RestoreWorld(trace.GetProperty("before"));
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        EpisodeTwoSpellView spell = session.Snapshot().Spells.Single(item => item.Index == 1);
        Require(spell.Name == "Detect Objects" && spell.ManaCost == 1 && spell.CanCast,
            "C2 learned Detect Objects is not exposed as castable.");
        EpisodeTwoSpellCastResult result = session.CastSpell(1);
        world = session.World;
        byte[] expectedData = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
        Require(result.Messages.SequenceEqual(new[] { "You sense objects" }) &&
                world.Player.Data.AsSpan(0, 0x5000).SequenceEqual(expectedData.AsSpan(0, 0x5000)),
            "C2 managed Detect Objects floor scan, visibility, mana or time differs from native.");
        CompareRecords(new ItemStore(world, image).Records, trace.GetProperty("after").GetProperty("allocations"));

        world = RestoreWorld(trace.GetProperty("before"));
        world.Player.Data[0x55C + 1 * 12] = 2;
        byte[] unsupportedCostData = world.Player.Data.ToArray();
        var unsupportedCostRecords = new ItemStore(world, image).Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        var unsupportedCostSession = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        bool unsupportedCostRefused = false;
        try { _ = unsupportedCostSession.CastSpell(1); }
        catch (NotSupportedException ex) when (ex.Message.Contains("Detect Objects mana cost", StringComparison.Ordinal)) { unsupportedCostRefused = true; }
        var unchangedCostRecords = new ItemStore(unsupportedCostSession.World, image).Records;
        Require(unsupportedCostRefused && unsupportedCostSession.World.Player.Data.AsSpan().SequenceEqual(unsupportedCostData) &&
                unchangedCostRecords.Count == unsupportedCostRecords.Count && unsupportedCostRecords.All(pair =>
                    unchangedCostRecords.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)),
            "C2 Detect Objects with an unknown mana cost did not refuse before mutation.");
    }

    static void CheckShieldSpellCastFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-shield-spell-cast-oracle.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == ShieldSpellCastResultHash &&
                root.GetProperty("traces").GetArrayLength() == 3,
            "C2 Shield spell-cast fixture identity changed.");
        JsonElement traces = root.GetProperty("traces"), first = traces[0], setup = first.GetProperty("setup");
        foreach (string key in new[] { "learningSlice", "castSlice", "effectDispatcherSlice", "effectSlice", "animationSlice" })
        {
            JsonElement slice = setup.GetProperty(key);
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 native Shield {key} instruction slice changed.");
        }

        for (int index = 0; index < traces.GetArrayLength(); index++)
        {
            JsonElement trace = traces[index];
            RecoveredEpisodeTwoStartWorld world = RestoreWorld(trace.GetProperty("before"));
            var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
            EpisodeTwoSpellView spell = session.Snapshot().Spells.Single(item => item.Index == 5);
            Require(spell.Name == "Shield" && spell.ManaCost == 1 && spell.CanCast,
                "C2 learned Shield is not exposed as castable.");
            EpisodeTwoSpellCastResult result = session.CastSpell(5);
            world = session.World;
            string expectedMessage = trace.GetProperty("statusCalls")[0][1].GetString()!;
            byte[] expectedData = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
            Require(result.Messages.SequenceEqual(new[] { expectedMessage }), $"C2 Shield case{index} messages differ from native.");
            if (!world.Player.Data.AsSpan(0, 0x5000).SequenceEqual(expectedData.AsSpan(0, 0x5000)))
            {
                int offset = Enumerable.Range(0, 0x5000).First(position => world.Player.Data[position] != expectedData[position]);
                throw new InvalidDataException($"C2 Shield case{index} data{offset:x} differs from native: managed={Convert.ToHexString(world.Player.Data.AsSpan(offset, Math.Min(10, 0x5000 - offset)))} native={Convert.ToHexString(expectedData.AsSpan(offset, Math.Min(10, 0x5000 - offset)))}.");
            }
            CompareRecords(new ItemStore(world, image).Records, trace.GetProperty("after").GetProperty("allocations"));
        }

        JsonElement expiry = root.GetProperty("shieldExpiry"), expirySetup = expiry.GetProperty("setup");
        Require(expiry.GetProperty("resultSha256").GetString() == "06d810a18a272d66eab785673eb15f81514693dfc2f485966c5cecd15c545edc" &&
                expiry.GetProperty("nativeReturn").GetInt32() == 1 &&
                expiry.GetProperty("statusCalls")[0][1].GetString() == EpisodeTwoItemUseRules.ShieldExpiredMessage,
            "C2 native Shield day-rollover callback changed.");
        foreach (string key in new[] { "calendarSlice", "timerSlice", "dispatcherSlice", "effectSlice" })
        {
            JsonElement slice = expirySetup.GetProperty(key);
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 Shield {key} instruction slice changed.");
        }
        byte[] expiryData = Convert.FromHexString(expiry.GetProperty("before").GetProperty("dataSegment").GetString()!);
        string? expiryMessage = null;
        EpisodeTwoPlayerMovementRules.AdvanceCalendar(expiryData, 1, allowKnownDayEffectTick: true,
            dayEffectExpired: messageText => expiryMessage = messageText);
        byte[] expectedExpiryData = Convert.FromHexString(expiry.GetProperty("after").GetProperty("dataSegment").GetString()!);
        Require(expiryData.AsSpan(0, 0x5000).SequenceEqual(expectedExpiryData.AsSpan(0, 0x5000)) &&
                expiryMessage == EpisodeTwoItemUseRules.ShieldExpiredMessage,
            "C2 Shield defense, callback or calendar differs from native.");

        RecoveredEpisodeTwoStartWorld altered = RestoreWorld(first.GetProperty("before"));
        altered.Player.Data[0x55C + 5 * 12] = 2;
        byte[] unsupportedCostData = altered.Player.Data.ToArray();
        var unsupportedCostRecords = new ItemStore(altered, image).Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        var unsupportedCostSession = new EpisodeTwoStartSession(image, altered, importedPartOne: false, showPartOneStory: false);
        bool refused = false;
        try { _ = unsupportedCostSession.CastSpell(5); }
        catch (NotSupportedException ex) when (ex.Message.Contains("Shield mana cost", StringComparison.Ordinal)) { refused = true; }
        var unchangedRecords = new ItemStore(unsupportedCostSession.World, image).Records;
        Require(refused && unsupportedCostSession.World.Player.Data.AsSpan().SequenceEqual(unsupportedCostData) &&
                unchangedRecords.Count == unsupportedCostRecords.Count && unsupportedCostRecords.All(pair =>
                    unchangedRecords.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)),
            "C2 Shield with an unknown learned cost did not refuse before mutation.");
    }

    static void CheckRuneOfReturnSpellCastFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-rune-of-return-spell-oracle.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == RuneOfReturnSpellCastResultHash &&
                root.GetProperty("traces").GetArrayLength() == 1,
            "C2 Rune of Return spell-cast fixture identity changed.");
        JsonElement trace = root.GetProperty("traces")[0], setup = trace.GetProperty("setup");
        foreach (string key in new[] { "learningSlice", "castSlice", "effectDispatcherSlice", "runeEffectSlice", "effectSlice" })
        {
            JsonElement slice = setup.GetProperty(key);
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 native Rune of Return {key} instruction slice changed.");
        }
        Require(trace.GetProperty("nativeReturn").GetInt32() == 1 &&
                trace.GetProperty("statusCalls")[0][1].GetString() == EpisodeTwoItemUseRules.RuneOfReturnCastMessage,
            "C2 native Rune of Return cast result changed.");
        RecoveredEpisodeTwoStartWorld world = RestoreWorld(trace.GetProperty("before"));
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        EpisodeTwoSpellView spell = session.Snapshot().Spells.Single(item => item.Index == 26);
        Require(spell.Name == "Rune of Return" && spell.ManaCost == 4 && spell.CanCast,
            "C2 learned Rune of Return is not exposed as castable.");
        EpisodeTwoSpellCastResult result = session.CastSpell(26);
        world = session.World;
        byte[] expectedData = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
        Require(result.Messages.SequenceEqual(new[] { EpisodeTwoItemUseRules.RuneOfReturnCastMessage }) &&
                world.Player.Data.AsSpan(0, 0x5000).SequenceEqual(expectedData.AsSpan(0, 0x5000)),
            "C2 managed Rune of Return cast differs from native.");
        CompareRecords(new ItemStore(world, image).Records, trace.GetProperty("after").GetProperty("allocations"));

        JsonElement expiry = root.GetProperty("expiry"), expirySetup = expiry.GetProperty("setup");
        Require(expiry.GetProperty("resultSha256").GetString() == "fdaeea4e0973e14b938a6f6d01b3280d3cd5c947b6a99afde18e12543dde01b9" &&
                expiry.GetProperty("nativeReturn").GetInt32() == 0 &&
                expiry.GetProperty("statusCalls")[0][1].GetString() == EpisodeTwoItemUseRules.RuneOfReturnExpiredMessage,
            "C2 native Rune of Return day-rollover callback changed.");
        foreach (string key in new[] { "calendarSlice", "timerSlice", "dispatcherSlice", "runeExpirySlice", "effectSlice" })
        {
            JsonElement slice = expirySetup.GetProperty(key);
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 Rune of Return {key} instruction slice changed.");
        }
        byte[] expiryData = Convert.FromHexString(expiry.GetProperty("before").GetProperty("dataSegment").GetString()!);
        string? expiryMessage = null;
        EpisodeTwoPlayerMovementRules.AdvanceCalendar(expiryData, 1, allowKnownDayEffectTick: true,
            dayEffectExpired: messageText => expiryMessage = messageText);
        byte[] expectedExpiryData = Convert.FromHexString(expiry.GetProperty("after").GetProperty("dataSegment").GetString()!);
        Require(expiryData.AsSpan(0, 0x5000).SequenceEqual(expectedExpiryData.AsSpan(0, 0x5000)) &&
                expiryMessage == EpisodeTwoItemUseRules.RuneOfReturnExpiredMessage,
            "C2 Rune of Return expiry state, callback or calendar differs from native.");

        JsonElement helm = root.GetProperty("helm"), helmCast = helm.GetProperty("cast"), helmExpiry = helm.GetProperty("expiry");
        JsonElement helmSetup = helmCast.GetProperty("setup"), helmExpirySetup = helmExpiry.GetProperty("setup");
        Require(helmCast.GetProperty("resultSha256").GetString() == "c89dcaa0516200793cb58634d9785ba9c5ae0243f11e5e9b5afb0591e721f311" &&
                helmCast.GetProperty("nativeReturn").GetInt32() == 1 &&
                helmCast.GetProperty("statusCalls")[0][1].GetString() == EpisodeTwoItemUseRules.RuneOfReturnHelmMessage &&
                helmExpiry.GetProperty("resultSha256").GetString() == "7ecf31b5caf32bde4c46f2e8b3de116d207454536c6508048b85a01ea3e1ae9e" &&
                helmExpiry.GetProperty("nativeReturn").GetInt32() == 0 &&
                helmExpiry.GetProperty("statusCalls")[0][1].GetString() == EpisodeTwoItemUseRules.RuneOfReturnHelmMessage,
            "C2 native Rune of Return Helm guard result changed.");
        foreach (string key in new[] { "learningSlice", "castSlice", "effectDispatcherSlice", "runeEffectSlice", "effectSlice", "helmFactorySlice" })
        {
            JsonElement slice = helmSetup.GetProperty(key);
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 native Rune of Return Helm {key} instruction slice changed.");
        }
        foreach (string key in new[] { "calendarSlice", "timerSlice", "dispatcherSlice", "runeExpirySlice", "effectSlice" })
        {
            JsonElement slice = helmExpirySetup.GetProperty(key);
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 native Rune of Return Helm expiry {key} instruction slice changed.");
        }
        RecoveredEpisodeTwoStartWorld helmWorld = RestoreWorld(helmCast.GetProperty("before"));
        var helmSession = new EpisodeTwoStartSession(image, helmWorld, importedPartOne: false, showPartOneStory: false);
        EpisodeTwoSpellView helmSpell = helmSession.Snapshot().Spells.Single(item => item.Index == 26);
        Require(helmSpell.CanCast && new ItemStore(helmSession.World, image).Records.Values.Any(raw =>
                    raw.Length >= 2 && raw[0] == 9 && raw[1] == 8),
            "C2 carried Helm of Absorption is not exposed with a castable Rune of Return.");
        EpisodeTwoSpellCastResult helmResult = helmSession.CastSpell(26);
        helmWorld = helmSession.World;
        byte[] expectedHelmData = Convert.FromHexString(helmCast.GetProperty("after").GetProperty("dataSegment").GetString()!);
        Require(helmResult.Messages.SequenceEqual(new[] { EpisodeTwoItemUseRules.RuneOfReturnHelmMessage }) &&
                helmWorld.Player.Data.AsSpan(0, 0x5000).SequenceEqual(expectedHelmData.AsSpan(0, 0x5000)),
            "C2 Rune of Return cast with the Helm of Absorption differs from native.");
        CompareRecords(new ItemStore(helmWorld, image).Records, helmCast.GetProperty("after").GetProperty("allocations"));

        byte[] helmExpiryData = Convert.FromHexString(helmExpiry.GetProperty("before").GetProperty("dataSegment").GetString()!);
        string? helmExpiryMessage = null;
        EpisodeTwoPlayerMovementRules.AdvanceCalendar(helmExpiryData, 1, allowKnownDayEffectTick: true,
            dayEffectExpired: messageText => helmExpiryMessage = messageText, runeBlockedByHelm: true);
        byte[] expectedHelmExpiryData = Convert.FromHexString(helmExpiry.GetProperty("after").GetProperty("dataSegment").GetString()!);
        Require(helmExpiryData.AsSpan(0, 0x5000).SequenceEqual(expectedHelmExpiryData.AsSpan(0, 0x5000)) &&
                helmExpiryMessage == EpisodeTwoItemUseRules.RuneOfReturnHelmMessage,
            "C2 Rune of Return Helm expiry state, callback or calendar differs from native.");

        JsonElement startLevels = root.GetProperty("startLevels");
        foreach (var (propertyName, label, castHash, expiryHash) in new[]
        {
            ("levelZero", "zero", "0b359824b857ebb51b162aca1019b2025968eb4f508ee99e3c60abc1ef728eaf",
                "61e5e2dde8439365d755b6e72c6e480c50f127299fb23cad6b511b6d16bc09b9"),
            ("levelOne", "one", "932311a9818958cca3f63b7ee7ee09fbb1fd6c71b0e7dc6523350f3ac627604f",
                "ea4648ab8d5920552136dd4ca743bed0f591bea98366b667be9b1eb561342b63")
        })
        {
            JsonElement startCast = startLevels.GetProperty(propertyName).GetProperty("cast");
            JsonElement startExpiry = startLevels.GetProperty(propertyName).GetProperty("expiry");
            Require(startCast.GetProperty("resultSha256").GetString() == castHash &&
                    startExpiry.GetProperty("resultSha256").GetString() == expiryHash &&
                    startCast.GetProperty("statusCalls")[0][1].GetString() == EpisodeTwoItemUseRules.RuneOfReturnCastMessage &&
                    startExpiry.GetProperty("statusCalls")[0][1].GetString() == EpisodeTwoItemUseRules.RuneOfReturnExpiredMessage,
                $"C2 native Rune of Return level-{label} cast/expiry result changed.");
            foreach (string key in new[] { "learningSlice", "castSlice", "effectDispatcherSlice", "runeEffectSlice", "effectSlice" })
            {
                JsonElement slice = startCast.GetProperty("setup").GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 level-{label} Rune of Return {key} instruction slice changed.");
            }
            foreach (string key in new[] { "calendarSlice", "timerSlice", "dispatcherSlice", "runeExpirySlice", "effectSlice" })
            {
                JsonElement slice = startExpiry.GetProperty("setup").GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 level-{label} Rune of Return {key} instruction slice changed.");
            }

            RecoveredEpisodeTwoStartWorld startWorld = RestoreWorld(startCast.GetProperty("before"));
            ushort expectedLevel = (ushort)(propertyName == "levelZero" ? 0 : 1);
            Require(BinaryPrimitives.ReadUInt16LittleEndian(startWorld.Player.Data.AsSpan(0x0096)) == expectedLevel,
                $"C2 level-{label} Rune of Return fixture has the wrong source level.");
            var startSession = new EpisodeTwoStartSession(image, startWorld, importedPartOne: false, showPartOneStory: false);
            EpisodeTwoSpellView startSpell = startSession.Snapshot().Spells.Single(item => item.Index == 26);
            Require(startSpell.Name == "Rune of Return" && startSpell.ManaCost == 4 && startSpell.CanCast,
                $"C2 level-{label} Rune of Return is not exposed as castable.");
            EpisodeTwoSpellCastResult startResult = startSession.CastSpell(26);
            startWorld = startSession.World;
            byte[] expectedStartData = Convert.FromHexString(startCast.GetProperty("after").GetProperty("dataSegment").GetString()!);
            Require(startResult.Messages.SequenceEqual(new[] { EpisodeTwoItemUseRules.RuneOfReturnCastMessage }) &&
                    startWorld.Player.Data.AsSpan(0, 0x5000).SequenceEqual(expectedStartData.AsSpan(0, 0x5000)) &&
                    BinaryPrimitives.ReadUInt16LittleEndian(startWorld.Player.Data.AsSpan(0x0096)) == expectedLevel,
                $"C2 managed level-{label} Rune of Return cast differs from native.");
            CompareRecords(new ItemStore(startWorld, image).Records, startCast.GetProperty("after").GetProperty("allocations"));

            byte[] startExpiryData = Convert.FromHexString(startExpiry.GetProperty("before").GetProperty("dataSegment").GetString()!);
            string? startExpiryMessage = null;
            EpisodeTwoPlayerMovementRules.AdvanceCalendar(startExpiryData, 1, allowKnownDayEffectTick: true,
                dayEffectExpired: messageText => startExpiryMessage = messageText);
            byte[] expectedStartExpiryData = Convert.FromHexString(startExpiry.GetProperty("after").GetProperty("dataSegment").GetString()!);
            Require(startExpiryData.AsSpan(0, 0x5000).SequenceEqual(expectedStartExpiryData.AsSpan(0, 0x5000)) &&
                    BinaryPrimitives.ReadUInt16LittleEndian(startExpiryData.AsSpan(0x0096)) == expectedLevel &&
                    startExpiryMessage == EpisodeTwoItemUseRules.RuneOfReturnExpiredMessage,
                $"C2 level-{label} Rune of Return expiry state, callback or calendar differs from native.");
        }

        RecoveredEpisodeTwoStartWorld altered = RestoreWorld(trace.GetProperty("before"));
        altered.Player.Data[0x55C + 26 * 12] = 5;
        byte[] unsupportedCostData = altered.Player.Data.ToArray();
        var unsupportedCostRecords = new ItemStore(altered, image).Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        var unsupportedCostSession = new EpisodeTwoStartSession(image, altered, importedPartOne: false, showPartOneStory: false);
        bool refused = false;
        try { _ = unsupportedCostSession.CastSpell(26); }
        catch (NotSupportedException ex) when (ex.Message.Contains("Rune of Return mana cost", StringComparison.Ordinal)) { refused = true; }
        var unchangedRecords = new ItemStore(unsupportedCostSession.World, image).Records;
        Require(refused && unsupportedCostSession.World.Player.Data.AsSpan().SequenceEqual(unsupportedCostData) &&
                unchangedRecords.Count == unsupportedCostRecords.Count && unsupportedCostRecords.All(pair =>
                    unchangedRecords.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)),
            "C2 Rune of Return with an unknown learned cost did not refuse before mutation.");

        RecoveredEpisodeTwoStartWorld levelThreeWorld = RestoreWorld(trace.GetProperty("before"));
        levelThreeWorld.Player.Data[0x0096] = 3;
        byte[] levelThreeData = levelThreeWorld.Player.Data.ToArray();
        var levelThreeRecords = new ItemStore(levelThreeWorld, image).Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        var levelThreeSession = new EpisodeTwoStartSession(image, levelThreeWorld, importedPartOne: false, showPartOneStory: false);
        bool levelThreeRefused = false;
        try { _ = levelThreeSession.CastSpell(26); }
        catch (NotSupportedException ex) when (ex.Message.Contains("levels zero through two", StringComparison.Ordinal)) { levelThreeRefused = true; }
        var levelThreeAfter = new ItemStore(levelThreeSession.World, image).Records;
        Require(levelThreeRefused && levelThreeSession.World.Player.Data.AsSpan().SequenceEqual(levelThreeData) &&
                levelThreeAfter.Count == levelThreeRecords.Count && levelThreeRecords.All(pair =>
                    levelThreeAfter.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)),
            "C2 dungeon-level Rune of Return cast did not refuse before mutation.");

        byte[] dungeonExpiryData = Convert.FromHexString(expiry.GetProperty("before").GetProperty("dataSegment").GetString()!);
        dungeonExpiryData[0x0096] = 3;
        byte[] dungeonExpiryBefore = dungeonExpiryData.ToArray();
        bool dungeonExpiryRefused = false;
        try
        {
            EpisodeTwoPlayerMovementRules.AdvanceCalendar(dungeonExpiryData, 1, allowKnownDayEffectTick: true,
                dayEffectExpired: _ => { });
        }
        catch (NotSupportedException ex) when (ex.Message.Contains("levels zero through two", StringComparison.Ordinal)) { dungeonExpiryRefused = true; }
        Require(dungeonExpiryRefused && dungeonExpiryData.AsSpan().SequenceEqual(dungeonExpiryBefore),
            "C2 dungeon-level Rune of Return expiry did not refuse before mutation.");
        Console.WriteLine("PASS C2 Rune of Return: native spell learning, level-zero/one/two casts, one-day RNG duration, effect list, mana/clock/RNG, day-rollover expiry, exact message, post-expiry state and carried-Helm cast/expiry guard match; dungeon levels refuse.");
    }

    static void CheckResistanceSpellCastFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-resistance-spell-cast-oracle.json.gz"));
        Require(Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))) == "f05f6574584aedeaf3c40450e2a3f64fbfc90dff297040d28e344f42306887a2",
            "C2 resistance spell-cast compressed fixture changed.");
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        JsonElement traces = root.GetProperty("traces");
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == ResistanceSpellCastResultHash && traces.GetArrayLength() == 5,
            "C2 resistance spell-cast fixture identity changed.");
        for (int index = 0; index < traces.GetArrayLength(); index++)
        {
            JsonElement trace = traces[index], setup = trace.GetProperty("setup");
            foreach (string key in new[] { "learningSlice", "castSlice", "effectDispatcherSlice", "resistanceEffectSlice", "resistanceCounterSlice", "timedEffectSlice" })
            {
                JsonElement slice = setup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 native resistance {key} instruction slice changed.");
            }
            RecoveredEpisodeTwoStartWorld world = RestoreWorld(trace.GetProperty("before"));
            var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
            int spellIndex = setup.GetProperty("spellIndex").GetInt32();
            EpisodeTwoSpellView spell = session.Snapshot().Spells.Single(item => item.Index == spellIndex);
            Require(spell.CanCast && spell.ManaCost == setup.GetProperty("manaCost").GetInt32(),
                "C2 learned resistance spell is not exposed with its native signed mana cost.");
            EpisodeTwoSpellCastResult result = session.CastSpell(spellIndex);
            world = session.World;
            byte[] expectedData = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
            string expectedMessage = trace.GetProperty("statusCalls")[0][1].GetString()!;
            Require(result.Messages.SequenceEqual(new[] { expectedMessage }) &&
                    world.Player.Data.AsSpan(0, 0x5000).SequenceEqual(expectedData.AsSpan(0, 0x5000)),
                $"C2 {spell.Name} message, resistance count, timed callback, mana or clock differs from native.");
            CompareRecords(new ItemStore(world, image).Records, trace.GetProperty("after").GetProperty("allocations"));

            JsonElement expiry = trace.GetProperty("expiry"), expirySetup = expiry.GetProperty("setup");
            foreach (string key in new[] { "calendarSlice", "timerSlice", "dispatcherSlice", "effectSlice", "resistanceCounterSlice" })
            {
                JsonElement slice = expirySetup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 native resistance expiry {key} instruction slice changed.");
            }
            byte[] expiryData = Convert.FromHexString(expiry.GetProperty("before").GetProperty("dataSegment").GetString()!);
            string? expiryMessage = null;
            EpisodeTwoPlayerMovementRules.AdvanceCalendar(expiryData, 1, allowKnownDayEffectTick: true,
                dayEffectExpired: messageText => expiryMessage = messageText);
            byte[] expectedExpiryData = Convert.FromHexString(expiry.GetProperty("after").GetProperty("dataSegment").GetString()!);
            Require(expiry.GetProperty("nativeReturn").GetInt32() == 1 &&
                    expiryData.AsSpan(0, 0x5000).SequenceEqual(expectedExpiryData.AsSpan(0, 0x5000)) &&
                    expiryMessage == expiry.GetProperty("statusCalls")[0][1].GetString(),
                $"C2 {spell.Name} expiry counter, timer or calendar differs from native.");
        }

        JsonElement stacking = root.GetProperty("stacking"), stackingSetup = stacking.GetProperty("setup");
        Require(stacking.GetProperty("resultSha256").GetString() == ResistanceSpellStackingHash &&
                stackingSetup.GetProperty("spellIndex").GetInt32() == 18,
            "C2 native resistance recast fixture identity changed.");
        foreach (string key in new[] { "castSlice", "effectDispatcherSlice", "resistanceEffectSlice", "timedEffectSlice" })
        {
            JsonElement slice = stackingSetup.GetProperty(key);
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 native resistance recast {key} instruction slice changed.");
        }
        RecoveredEpisodeTwoStartWorld stackingWorld = RestoreWorld(stacking.GetProperty("before"));
        var stackingSession = new EpisodeTwoStartSession(image, stackingWorld, importedPartOne: false, showPartOneStory: false);
        int stackingSpell = stackingSetup.GetProperty("spellIndex").GetInt32();
        _ = stackingSession.CastSpell(stackingSpell);
        Require(stackingSession.Snapshot().Spells.Single(item => item.Index == stackingSpell).CanCast,
            "C2 same-element resistance recast is not exposed as castable.");
        EpisodeTwoSpellCastResult recast = stackingSession.CastSpell(stackingSpell);
        byte[] expectedStack = Convert.FromHexString(stacking.GetProperty("after").GetProperty("dataSegment").GetString()!);
        RecoveredEpisodeTwoStartWorld stackedWorld = stackingSession.World;
        Require(recast.Messages.SequenceEqual(stacking.GetProperty("statusCalls").EnumerateArray()
                    .Select(call => call[1].GetString()!)) &&
                stackedWorld.Player.Data.AsSpan(0, 0x5000).SequenceEqual(expectedStack.AsSpan(0, 0x5000)),
            "C2 same-element resistance recast counter, timer, mana, clock or message differs from native.");
        CompareRecords(new ItemStore(stackedWorld, image).Records, stacking.GetProperty("after").GetProperty("allocations"));

        JsonElement stackedExpiry = stacking.GetProperty("expiry"), stackedExpirySetup = stackedExpiry.GetProperty("setup");
        foreach (string key in new[] { "calendarSlice", "timerSlice", "dispatcherSlice", "effectSlice", "resistanceCounterSlice" })
        {
            JsonElement slice = stackedExpirySetup.GetProperty(key);
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 native stacked resistance expiry {key} instruction slice changed.");
        }
        RecoveredEpisodeTwoStartWorld expiryWorld = RestoreWorld(stackedExpiry.GetProperty("before"));
        var expiryItems = new ItemStore(expiryWorld, image);
        List<string> expiryMessageList = [];
        EpisodeTwoPlayerMovementRules.AdvanceCalendar(expiryWorld.Player.Data, 1, allowKnownDayEffectTick: true,
            advancePlayerExpiry: days => expiryMessageList.AddRange(PlayerExpiryQueue.AdvanceEpisodeTwo(
                expiryWorld.Player.Data, expiryItems, days)));
        string[] expiryMessages = expiryMessageList.ToArray();
        byte[] expectedStackExpiry = Convert.FromHexString(stackedExpiry.GetProperty("after").GetProperty("dataSegment").GetString()!);
        string[] expectedExpiryMessages = stackedExpiry.GetProperty("statusCalls").EnumerateArray()
            .Select(call => call[1].GetString()!).ToArray();
        bool expiryDataMatches = expiryWorld.Player.Data.AsSpan(0, 0x5000).SequenceEqual(expectedStackExpiry.AsSpan(0, 0x5000));
        string expiryDifferences = string.Join(",", Enumerable.Range(0, 0x5000)
            .Where(offset => expiryWorld.Player.Data[offset] != expectedStackExpiry[offset]).Take(16)
            .Select(offset => $"{offset:x4}:{expiryWorld.Player.Data[offset]:x2}/{expectedStackExpiry[offset]:x2}"));
        Require(stackedExpiry.GetProperty("nativeReturn").GetInt32() == 1 &&
                expiryMessages.SequenceEqual(expectedExpiryMessages) && expiryDataMatches,
            $"C2 stacked resistance expiry differs: messages {string.Join("|", expiryMessages)}, data={expiryDataMatches}, " +
            $"counter {ItemStore.Word(expiryWorld.Player.Data, 0x4A1E)}/{ItemStore.Word(expectedStackExpiry, 0x4A1E)}, " +
            $"timer {ItemStore.Word(expiryWorld.Player.Data, 0x4F1E)}/{ItemStore.Word(expectedStackExpiry, 0x4F1E)}, " +
            $"queue {ItemStore.Word(expiryWorld.Player.Data, 0x4DEC):x4}/{ItemStore.Word(expectedStackExpiry, 0x4DEC):x4}; bytes {expiryDifferences}.");
        CompareRecords(expiryItems.Records, stackedExpiry.GetProperty("after").GetProperty("allocations"));

        byte[] queuedData = stackedWorld.Player.Data.ToArray();
        var queuedRecords = new ItemStore(stackedWorld, image).Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        bool queuedRefused = false;
        try { _ = stackingSession.CastSpell(stackingSpell); }
        catch (NotSupportedException ex) when (ex.Message.Contains("stacking and overlapping timers", StringComparison.Ordinal)) { queuedRefused = true; }
        var unchangedQueuedRecords = new ItemStore(stackingSession.World, image).Records;
        Require(queuedRefused && stackingSession.World.Player.Data.AsSpan().SequenceEqual(queuedData) &&
                unchangedQueuedRecords.Count == queuedRecords.Count && queuedRecords.All(pair =>
                    unchangedQueuedRecords.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)),
            "C2 resistance recast with a pending timed-effect queue did not refuse atomically.");

        JsonElement mixed = root.GetProperty("mixed"), mixedSetup = mixed.GetProperty("setup");
        Require(mixed.GetProperty("resultSha256").GetString() == ResistanceSpellMixedHash &&
                mixedSetup.GetProperty("spellIndex").GetInt32() == 19 && mixedSetup.GetProperty("learnedByNativeRoutine").GetBoolean() &&
                mixed.GetProperty("learningCalls")[0][0][1].GetString() == "You learn the spell of Resist Fire" &&
                mixed.GetProperty("learningCalls")[1][0][1].GetString() == "You learn the spell of Resist Cold",
            "C2 native mixed resistance fixture identity changed.");
        foreach (string key in new[] { "learningSlice", "castSlice", "effectDispatcherSlice", "resistanceEffectSlice", "timedEffectSlice", "calendarSlice", "timerSlice", "dispatcherSlice", "effectSlice", "resistanceCounterSlice" })
        {
            JsonElement slice = mixedSetup.GetProperty(key);
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 native mixed resistance {key} instruction slice changed.");
        }
        RecoveredEpisodeTwoStartWorld mixedWorld = RestoreWorld(mixed.GetProperty("before"));
        var mixedSession = new EpisodeTwoStartSession(image, mixedWorld, importedPartOne: false, showPartOneStory: false);
        EpisodeTwoSpellView coldSpell = mixedSession.Snapshot().Spells.Single(item => item.Index == 19);
        Require(coldSpell.CanCast && coldSpell.ManaCost == 4, "C2 synthetic learned Resist Cold route is unavailable.");
        EpisodeTwoSpellCastResult coldResult = mixedSession.CastSpell(19);
        RecoveredEpisodeTwoStartWorld coldWorld = mixedSession.World;
        byte[] expectedMixed = Convert.FromHexString(mixed.GetProperty("after").GetProperty("dataSegment").GetString()!);
        Require(coldResult.Messages.SequenceEqual(mixed.GetProperty("statusCalls").EnumerateArray()
                    .Select(call => call[1].GetString()!)) &&
                coldWorld.Player.Data.AsSpan(0, 0x5000).SequenceEqual(expectedMixed.AsSpan(0, 0x5000)),
            "C2 Resist Cold queued behind active Fire counter, timer, mana, clock or message differs from native.");
        CompareRecords(new ItemStore(coldWorld, image).Records, mixed.GetProperty("after").GetProperty("allocations"));

        JsonElement mixedExpiry = mixed.GetProperty("expiry");
        RecoveredEpisodeTwoStartWorld mixedExpiryWorld = RestoreWorld(mixedExpiry.GetProperty("before"));
        var mixedExpiryItems = new ItemStore(mixedExpiryWorld, image);
        List<string> mixedExpiryMessageList = [];
        EpisodeTwoPlayerMovementRules.AdvanceCalendar(mixedExpiryWorld.Player.Data, 1, allowKnownDayEffectTick: true,
            advancePlayerExpiry: days => mixedExpiryMessageList.AddRange(PlayerExpiryQueue.AdvanceEpisodeTwo(
                mixedExpiryWorld.Player.Data, mixedExpiryItems, days)));
        byte[] expectedMixedExpiry = Convert.FromHexString(mixedExpiry.GetProperty("after").GetProperty("dataSegment").GetString()!);
        Require(mixedExpiry.GetProperty("nativeReturn").GetInt32() == 1 &&
                mixedExpiryMessageList.SequenceEqual(mixedExpiry.GetProperty("statusCalls").EnumerateArray()
                    .Select(call => call[1].GetString()!)) &&
                mixedExpiryWorld.Player.Data.AsSpan(0, 0x5000).SequenceEqual(expectedMixedExpiry.AsSpan(0, 0x5000)),
            "C2 mixed Fire/Cold expiry order, counters, calendar or messages differ from native.");
        CompareRecords(mixedExpiryItems.Records, mixedExpiry.GetProperty("after").GetProperty("allocations"));
    }

    static void CheckDetectMonstersSpellCastFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-detect-monsters-spell-cast-oracle.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == DetectMonstersSpellCastResultHash &&
                root.GetProperty("traces").GetArrayLength() == 1,
            "C2 Detect Monsters spell-cast fixture identity changed.");
        JsonElement trace = root.GetProperty("traces")[0], setup = trace.GetProperty("setup");
        foreach (string key in new[] { "learningSlice", "castSlice", "effectDispatcherSlice", "effectSlice" })
        {
            JsonElement slice = setup.GetProperty(key);
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 native Detect Monsters {key} instruction slice changed.");
        }
        Require(trace.GetProperty("nativeReturn").GetInt32() == 0 &&
                trace.GetProperty("statusCalls")[0][1].GetString() == "You sense monsters" &&
                setup.GetProperty("spellIndex").GetInt32() == 8 && setup.GetProperty("manaCost").GetInt32() == 3 &&
                setup.GetProperty("castingTime").GetInt32() == 300 && setup.GetProperty("duration").GetInt32() == 16,
            "C2 native Detect Monsters spell cast changed.");

        RecoveredEpisodeTwoStartWorld world = RestoreWorld(trace.GetProperty("before"));
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        EpisodeTwoSpellView spell = session.Snapshot().Spells.Single(item => item.Index == 8);
        Require(spell.Name == "Detect Monsters" && spell.ManaCost == 3 && spell.CanCast,
            "C2 learned Detect Monsters is not exposed as castable.");
        EpisodeTwoSpellCastResult result = session.CastSpell(8);
        world = session.World;
        byte[] expectedData = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
        Require(result.Messages.SequenceEqual(new[] { "You sense monsters" }) &&
                world.Player.Data.AsSpan(0, 0x5000).SequenceEqual(expectedData.AsSpan(0, 0x5000)),
            "C2 managed Detect Monsters counter, expiry or time differs from native.");
        CompareRecords(new ItemStore(world, image).Records, trace.GetProperty("after").GetProperty("allocations"));

        world = RestoreWorld(trace.GetProperty("before"));
        world.Player.Data[0x55C + 8 * 12] = 2;
        byte[] unsupportedCostData = world.Player.Data.ToArray();
        var unsupportedCostRecords = new ItemStore(world, image).Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        var unsupportedCostSession = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        bool unsupportedCostRefused = false;
        try { _ = unsupportedCostSession.CastSpell(8); }
        catch (NotSupportedException ex) when (ex.Message.Contains("Detect Monsters mana cost", StringComparison.Ordinal)) { unsupportedCostRefused = true; }
        var unchangedCostRecords = new ItemStore(unsupportedCostSession.World, image).Records;
        Require(unsupportedCostRefused && unsupportedCostSession.World.Player.Data.AsSpan().SequenceEqual(unsupportedCostData) &&
                unchangedCostRecords.Count == unsupportedCostRecords.Count && unsupportedCostRecords.All(pair =>
                    unchangedCostRecords.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)),
            "C2 Detect Monsters with an unknown mana cost did not refuse before mutation.");
    }

    static void CheckDetectTrapsSpellCastFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-detect-traps-spell-cast-oracle.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == DetectTrapsSpellCastResultHash &&
                root.GetProperty("traces").GetArrayLength() == 1,
            "C2 Detect Traps spell-cast fixture identity changed.");
        JsonElement trace = root.GetProperty("traces")[0], setup = trace.GetProperty("setup");
        foreach (string key in new[] { "learningSlice", "castSlice", "effectDispatcherSlice", "trapScanSlice", "animationSlice" })
        {
            JsonElement slice = setup.GetProperty(key);
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 native Detect Traps {key} instruction slice changed.");
        }
        Require(trace.GetProperty("nativeReturn").GetInt32() == 0 &&
                trace.GetProperty("statusCalls")[0][1].GetString() == "You sense traps" &&
                setup.GetProperty("spellIndex").GetInt32() == 9 && setup.GetProperty("manaCost").GetInt32() == 3 &&
                setup.GetProperty("castingTime").GetInt32() == 300,
            "C2 native Detect Traps spell cast changed.");

        RecoveredEpisodeTwoStartWorld world = RestoreWorld(trace.GetProperty("before"));
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        EpisodeTwoSpellView spell = session.Snapshot().Spells.Single(item => item.Index == 9);
        Require(spell.Name == "Detect Traps" && spell.ManaCost == 3 && spell.CanCast,
            "C2 learned Detect Traps is not exposed as castable.");
        EpisodeTwoSpellCastResult result = session.CastSpell(9);
        world = session.World;
        byte[] expectedData = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
        Require(result.Messages.SequenceEqual(new[] { "You sense traps" }) &&
                world.Player.Data.AsSpan(0, 0x5000).SequenceEqual(expectedData.AsSpan(0, 0x5000)),
            "C2 managed Detect Traps map, visibility, mana, time or RNG differs from native.");
        CompareRecords(new ItemStore(world, image).Records, trace.GetProperty("after").GetProperty("allocations"));

        world = RestoreWorld(trace.GetProperty("before"));
        world.Player.Data[0x55C + 9 * 12] = 4;
        byte[] unsupportedCostData = world.Player.Data.ToArray();
        var unsupportedCostRecords = new ItemStore(world, image).Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        var unsupportedCostSession = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        bool unsupportedCostRefused = false;
        try { _ = unsupportedCostSession.CastSpell(9); }
        catch (NotSupportedException ex) when (ex.Message.Contains("Detect Traps mana cost", StringComparison.Ordinal)) { unsupportedCostRefused = true; }
        var unchangedCostRecords = new ItemStore(unsupportedCostSession.World, image).Records;
        Require(unsupportedCostRefused && unsupportedCostSession.World.Player.Data.AsSpan().SequenceEqual(unsupportedCostData) &&
                unchangedCostRecords.Count == unsupportedCostRecords.Count && unsupportedCostRecords.All(pair =>
                    unchangedCostRecords.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)),
            "C2 Detect Traps with an unknown mana cost did not refuse before mutation.");
    }

    static void CheckNeutralizePoisonSpellCastFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-neutralize-poison-spell-cast-oracle.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == NeutralizePoisonSpellCastResultHash &&
                root.GetProperty("traces").GetArrayLength() == 1,
            "C2 Neutralize Poison spell-cast fixture identity changed.");
        JsonElement trace = root.GetProperty("traces")[0], setup = trace.GetProperty("setup");
        foreach (string key in new[] { "learningSlice", "castSlice", "effectDispatcherSlice", "effectSlice", "queueRemovalSlice" })
        {
            JsonElement slice = setup.GetProperty(key);
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 native Neutralize Poison {key} instruction slice changed.");
        }
        Require(trace.GetProperty("nativeReturn").GetInt32() == 1 &&
                trace.GetProperty("statusCalls")[0][1].GetString() == EpisodeTwoItemUseRules.NeutralizePoisonMessage &&
                setup.GetProperty("spellIndex").GetInt32() == 12 && setup.GetProperty("manaCost").GetInt32() == 4 &&
                setup.GetProperty("castingTime").GetInt32() == 50,
            "C2 native Neutralize Poison spell cast changed.");

        RecoveredEpisodeTwoStartWorld world = RestoreWorld(trace.GetProperty("before"));
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        EpisodeTwoSpellView spell = session.Snapshot().Spells.Single(item => item.Index == 12);
        Require(spell.Name == "Neutralize Poison" && spell.ManaCost == 4 && spell.CanCast,
            "C2 learned Neutralize Poison is not exposed as castable.");
        EpisodeTwoSpellCastResult result = session.CastSpell(12);
        world = session.World;
        byte[] expectedData = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
        byte[] data = world.Player.Data;
        Require(result.Messages.SequenceEqual(new[] { EpisodeTwoItemUseRules.NeutralizePoisonMessage }),
            "C2 managed Neutralize Poison message differs from native.");
        Require(data.AsSpan(0, 0x5000).SequenceEqual(expectedData.AsSpan(0, 0x5000)),
            "C2 managed Neutralize Poison player data differs from native.");
        Require(ItemStore.Word(data, 0x40C) == 0 && ItemStore.Word(data, 0x40E) == 0,
            "C2 managed Neutralize Poison did not clear both queue pointers.");
        CompareRecords(new ItemStore(world, image).Records, trace.GetProperty("after").GetProperty("allocations"));

        world = RestoreWorld(trace.GetProperty("before"));
        world.Player.Data[0x55C + 12 * 12] = 5;
        byte[] unsupportedCostData = world.Player.Data.ToArray();
        var unsupportedCostRecords = new ItemStore(world, image).Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        var unsupportedCostSession = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        bool unsupportedCostRefused = false;
        try { _ = unsupportedCostSession.CastSpell(12); }
        catch (NotSupportedException ex) when (ex.Message.Contains("Neutralize Poison mana cost", StringComparison.Ordinal)) { unsupportedCostRefused = true; }
        var unchangedCostRecords = new ItemStore(unsupportedCostSession.World, image).Records;
        Require(unsupportedCostRefused && unsupportedCostSession.World.Player.Data.AsSpan().SequenceEqual(unsupportedCostData) &&
                unchangedCostRecords.Count == unsupportedCostRecords.Count && unsupportedCostRecords.All(pair =>
                    unchangedCostRecords.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)),
            "C2 Neutralize Poison with an unknown mana cost did not refuse before mutation.");
    }

    static void CheckRestoreAttributeFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-restore-attributes-oracle.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == RestoreAttributeResultHash && root.GetProperty("traces").GetArrayLength() == 176,
            "C2 Restore Attribute native fixture identity changed.");
        string[] messages = ["You feel stronger!", "You feel smarter!", "You feel hardier!", "You feel nimbler!"];
        foreach (JsonElement trace in root.GetProperty("traces").EnumerateArray())
        {
            JsonElement setup = trace.GetProperty("setup");
            int attribute = setup.GetProperty("attribute").GetInt32();
            JsonElement statusCalls = trace.GetProperty("statusCalls");
            string[] expectedMessages = statusCalls.EnumerateArray().Select(call => call[1].GetString()!).ToArray();
            string[] criticalMessages = ["Your Strength is critically low!", "Your Intelligence is critically low!",
                "Your Constitution is critically low!", "Your Dexterity is critically low!"];
            int penaltyCount = (setup.GetProperty("modifier4").GetInt32() < 0 ? 1 : 0) +
                (setup.GetProperty("modifier2").GetInt32() < 0 ? 1 : 0);
            Require(expectedMessages.Count(message => message == messages[attribute]) == penaltyCount &&
                    expectedMessages.All(message => message == messages[attribute] || message == criticalMessages[attribute]) &&
                    setup.GetProperty("factorySubtype").GetInt32() == attribute + 23 &&
                    EpisodeTwoItemUseRules.TryReadRestoreAttributePotion(
                        Convert.FromHexString(trace.GetProperty("before").GetProperty("allocations").EnumerateArray()
                            .Single(item => item.GetProperty("handle").GetUInt16() == setup.GetProperty("itemHandle").GetUInt16())
                            .GetProperty("hex").GetString()!), out int factoryAttribute) && factoryAttribute == attribute,
                $"C2 native Restore Attribute subtype {setup.GetProperty("factorySubtype")} changed.");
            foreach (string key in new[] { "factorySlice", "useSlice", "effectSlice", "attributeSlice", "derivedSlice" })
            {
                JsonElement slice = setup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 Restore Attribute {key} instruction slice changed.");
            }
            RunRestoreAttributeTrace(image, trace, expectedMessages, attribute);
        }
    }

    static void RunRestoreAttributeTrace(NeImage image, JsonElement trace, string[] messages, int attribute)
    {
        JsonElement setup = trace.GetProperty("setup");
        RecoveredEpisodeTwoStartWorld world = RestoreWorld(trace.GetProperty("before"));
        ushort handle = setup.GetProperty("itemHandle").GetUInt16();
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        Require(session.Snapshot().Bag.Any(item => item.Handle == handle && item.Name == "A Potion" && item.CanUse),
            $"C2 captured Restore Attribute potion {setup.GetProperty("factorySubtype")} is not exposed for use.");
        EpisodeTwoItemUseResult result = session.Use(handle);
        world = session.World;
        byte[] expected = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
        Require(result.Messages.SequenceEqual(messages) && result.State.Bag.All(item => item.Handle != handle) &&
                world.Player.Data.AsSpan(0x3D0A, 4).SequenceEqual(expected.AsSpan(0x3D0A, 4)) &&
                world.Player.Data.AsSpan(0x3D7C, 4).SequenceEqual(expected.AsSpan(0x3D7C, 4)) &&
                world.Player.Data.AsSpan(0x4D5C, 3).SequenceEqual(expected.AsSpan(0x4D5C, 3)) &&
                world.Player.Data.AsSpan(0x4DEE, 20).SequenceEqual(expected.AsSpan(0x4DEE, 20)) &&
                world.Player.Data.AsSpan(0x4E02, 8).SequenceEqual(expected.AsSpan(0x4E02, 8)) &&
                world.Player.Data.AsSpan(0x4E14, 2).SequenceEqual(expected.AsSpan(0x4E14, 2)) &&
                world.Player.Data.AsSpan(0x4E16, 2).SequenceEqual(expected.AsSpan(0x4E16, 2)) &&
                world.Player.Data.AsSpan(0x4E18, 2).SequenceEqual(expected.AsSpan(0x4E18, 2)) &&
                (attribute != 0 || world.Player.Data.AsSpan(0x4E1E, 2).SequenceEqual(expected.AsSpan(0x4E1E, 2))),
            $"C2 managed Restore Attribute {setup.GetProperty("factorySubtype")} differs from native.");
        CompareRecords(new ItemStore(world, image).Records, trace.GetProperty("after").GetProperty("allocations"));

        RecoveredEpisodeTwoStartWorld unsupportedWorld = RestoreWorld(trace.GetProperty("before"));
        unsupportedWorld.Player.Data[0x4DF6 + attribute] = 0xFC;
        byte[] unsupportedData = unsupportedWorld.Player.Data.ToArray();
        var unsupportedRecords = new ItemStore(unsupportedWorld, image).Records
            .ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        bool refused = false;
        try { _ = new EpisodeTwoStartSession(image, unsupportedWorld, importedPartOne: false, showPartOneStory: false).Use(handle); }
        catch (NotSupportedException ex) when (ex.Message.Contains("captured modifier values", StringComparison.Ordinal)) { refused = true; }
        var unchanged = new ItemStore(unsupportedWorld, image).Records;
        Require(refused && unsupportedWorld.Player.Data.AsSpan().SequenceEqual(unsupportedData) &&
                unchanged.Count == unsupportedRecords.Count && unsupportedRecords.All(pair =>
                    unchanged.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)),
            "C2 Restore Attribute did not refuse an unrecovered modifier state before mutation.");
    }

    static void CheckStatChangePotionFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-stat-change-potions-oracle.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == StatChangePotionResultHash && root.GetProperty("traces").GetArrayLength() == 89,
            "C2 stat-change potion native fixture identity changed.");
        string[] positive = ["You feel stronger!", "You feel smarter!", "You feel hardier!", "You feel nimbler!"];
        string[] negative = ["You feel weaker!", "You feel stupider!", "You feel frailer!", "You feel clumsier!"];
        string[] critical = ["Your Strength is critically low!", "Your Intelligence is critically low!",
            "Your Constitution is critically low!", "Your Dexterity is critically low!"];
        foreach (JsonElement trace in root.GetProperty("traces").EnumerateArray())
        {
            JsonElement setup = trace.GetProperty("setup");
            int subtype = setup.GetProperty("factorySubtype").GetInt32();
            int attribute = setup.GetProperty("attribute").GetInt32();
            bool increase = subtype >= 38;
            bool deathCase = setup.GetProperty("deathCase").GetBoolean();
            JsonElement statusCalls = trace.GetProperty("statusCalls");
            string[] expectedMessages = statusCalls.EnumerateArray().Select(call => call[1].GetString()!).ToArray();
            Require(subtype is >= 34 and <= 41 && attribute == (subtype - 34) % 4 &&
                    expectedMessages[0] == (increase ? positive[attribute] : negative[attribute]) &&
                    expectedMessages.Skip(1).All(message => message == critical[attribute]) && expectedMessages.Length <= 2 &&
                    (!deathCase || (subtype == 36 && setup.GetProperty("currentHealth").GetInt32() == 1 && trace.GetProperty("nativeReturn").GetInt32() == 0)) &&
                    EpisodeTwoItemUseRules.TryReadAttributeChangePotion(
                        Convert.FromHexString(trace.GetProperty("before").GetProperty("allocations").EnumerateArray()
                            .Single(item => item.GetProperty("handle").GetUInt16() == setup.GetProperty("itemHandle").GetUInt16())
                            .GetProperty("hex").GetString()!), out int factoryAttribute, out bool factoryIncrease) &&
                    factoryAttribute == attribute && factoryIncrease == increase,
                $"C2 native stat-change potion subtype {subtype} changed.");
            foreach (string key in new[] { "factorySlice", "useSlice", "effectSlice", "attributeSlice", "derivedSlice", "strengthCapacitySlice", "loadSlice" })
            {
                JsonElement slice = setup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 stat-change potion {key} instruction slice changed.");
            }
            RunStatChangePotionTrace(image, trace, expectedMessages, attribute, increase);
        }
    }

    static void CheckSpellCastFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-spell-cast-oracle.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == SpellCastResultHash && root.GetProperty("traces").GetArrayLength() == 5,
            "C2 spell-cast fixture identity changed.");
        foreach (JsonElement trace in root.GetProperty("traces").EnumerateArray())
        {
            JsonElement setup = trace.GetProperty("setup");
            foreach (string key in new[] { "learningSlice", "castSlice", "effectDispatcherSlice", "effectSlice" })
            {
                JsonElement slice = setup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 native spell-cast {key} instruction slice changed.");
            }
            Require(trace.GetProperty("nativeReturn").GetInt32() == 1 &&
                    trace.GetProperty("statusCalls")[0][1].GetString() == "You feel healthier!",
                "C2 native Heal Minor Wounds cast result changed.");
            RecoveredEpisodeTwoStartWorld world = RestoreWorld(trace.GetProperty("before"));
            var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
            EpisodeTwoSpellView spell = session.Snapshot().Spells.Single(item => item.Index == 0);
            Require(spell.Name == "Heal Minor Wounds" && spell.ManaCost == 1 && spell.CanCast,
                "C2 learned Heal Minor Wounds is not exposed as castable.");
            EpisodeTwoSpellCastResult result = session.CastSpell(0);
            world = session.World;
            byte[] expectedData = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
            byte[] data = world.Player.Data;
            Require(result.Messages.SequenceEqual(new[] { "You feel healthier!" }) &&
                    data.AsSpan(0x3D0A, 4).SequenceEqual(expectedData.AsSpan(0x3D0A, 4)) &&
                    data.AsSpan(0x4D5C, 3).SequenceEqual(expectedData.AsSpan(0x4D5C, 3)) &&
                    data.AsSpan(0x4E02, 8).SequenceEqual(expectedData.AsSpan(0x4E02, 8)) &&
                    data.AsSpan(0x4FCA, 4).SequenceEqual(expectedData.AsSpan(0x4FCA, 4)) &&
                    data.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedData.AsSpan(0x0CF2, 0x3000)),
                $"C2 managed Heal Minor Wounds cast differs from native at {trace.GetProperty("name").GetString()}.");
            CompareRecords(new ItemStore(world, image).Records, trace.GetProperty("after").GetProperty("allocations"));
        }
        RequireHealingRefusal(image, root.GetProperty("traces")[0], 0);

        JsonElement first = root.GetProperty("traces")[0];
        foreach ((int index, int mutationOffset, byte[] mutation, string message) in new[]
        {
            (1, -1, Array.Empty<byte>(), "unsupported spell"),
            (0, 0x55C, new byte[] { 0xFF }, "unlearned spell"),
            (0, 0x4E06, new byte[] { 0, 0 }, "insufficient mana"),
            (0, 0x4E02, new byte[] { 0xFF, 0xFF }, "invalid healing health"),
            (0, 0x55E, new byte[] { 51, 0 }, "unsupported casting time"),
            (0, 0x4FCE, new byte[] { 4 }, "dead player")
        })
        {
            RecoveredEpisodeTwoStartWorld world = RestoreWorld(first.GetProperty("before"));
            if (mutationOffset >= 0) mutation.CopyTo(world.Player.Data, mutationOffset);
            byte[] data = world.Player.Data.ToArray();
            var records = world.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
            if (message == "insufficient mana")
                Require(session.Snapshot().Spells.Single(spell => spell.Index == 0).CanCast,
                    "C2 Heal Minor Wounds is not offered for native overdraw confirmation.");
            else if (message == "invalid healing health")
                Require(!session.Snapshot().Spells.Single(spell => spell.Index == 0).CanCast,
                    "C2 Heal Minor Wounds remained available with invalid health.");
            bool refused = false;
            try { _ = session.CastSpell(index); }
            catch (NotSupportedException) { refused = true; }
            catch (ArgumentException) { refused = true; }
            var after = session.World;
            Require(refused && after.Player.Data.AsSpan().SequenceEqual(data) && after.Player.Items.Count == records.Count &&
                    records.All(pair => after.Player.Items.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)),
                $"C2 {message} did not refuse before mutation.");
        }
    }

    static void CheckClairvoyanceSpellFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-clairvoyance-spell-oracle.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == ClairvoyanceSpellResultHash && root.GetProperty("traces").GetArrayLength() == 4,
            "C2 Clairvoyance fixture identity changed.");
        foreach (JsonElement trace in root.GetProperty("traces").EnumerateArray())
        {
            JsonElement setup = trace.GetProperty("setup");
            foreach (string key in new[] { "learningSlice", "castSlice", "targetStartSlice", "dispatcherSlice", "inputDispatcherSlice", "clairvoyanceEffectSlice" })
            {
                JsonElement slice = setup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 Clairvoyance {key} instruction slice changed.");
            }

            RecoveredEpisodeTwoStartWorld initial = RestoreWorld(trace.GetProperty("initial"));
            var session = new EpisodeTwoStartSession(image, initial, importedPartOne: false, showPartOneStory: false);
            EpisodeTwoSpellCastResult started = session.CastSpell(6);
            JsonElement before = trace.GetProperty("before");
            byte[] expectedPending = Convert.FromHexString(before.GetProperty("dataSegment").GetString()!);
            byte[] actualPending = session.World.Player.Data;
            Require(started.Messages.SequenceEqual(trace.GetProperty("startMessages").EnumerateArray().Select(item => item[1].GetString()!)) &&
                    setup.GetProperty("manaCost").GetInt32() == 4 && setup.GetProperty("castingTime").GetInt32() == 300 &&
                    started.State.Targeting == "clairvoyance-spell" && started.State.Spells.Single(spell => spell.Index == 6) is { Name: "Clairvoyance", ManaCost: 4 } &&
                    actualPending.AsSpan(0x0098, 2).SequenceEqual(expectedPending.AsSpan(0x0098, 2)) &&
                    actualPending.AsSpan(0x0238, 6).SequenceEqual(expectedPending.AsSpan(0x0238, 6)) &&
                    actualPending.AsSpan(0x074E, 2).SequenceEqual(expectedPending.AsSpan(0x074E, 2)) &&
                    actualPending.AsSpan(0x4E06, 2).SequenceEqual(expectedPending.AsSpan(0x4E06, 2)) &&
                    actualPending.AsSpan(0x3D0A, 4).SequenceEqual(expectedPending.AsSpan(0x3D0A, 4)) &&
                    actualPending.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedPending.AsSpan(0x0CF2, 0x3000)),
                $"C2 Clairvoyance pending state differs from native at {trace.GetProperty("name").GetString()}: targeting={started.State.Targeting}, mana={Convert.ToHexString(actualPending.AsSpan(0x4E06, 2))}/{Convert.ToHexString(expectedPending.AsSpan(0x4E06, 2))}, clock={Convert.ToHexString(actualPending.AsSpan(0x3D0A, 4))}/{Convert.ToHexString(expectedPending.AsSpan(0x3D0A, 4))}, target={Convert.ToHexString(actualPending.AsSpan(0x074E, 2))}/{Convert.ToHexString(expectedPending.AsSpan(0x074E, 2))}, control={Convert.ToHexString(actualPending.AsSpan(0x0098, 2))}/{Convert.ToHexString(expectedPending.AsSpan(0x0098, 2))}, action={Convert.ToHexString(actualPending.AsSpan(0x0238, 6))}/{Convert.ToHexString(expectedPending.AsSpan(0x0238, 6))}, map={actualPending.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedPending.AsSpan(0x0CF2, 0x3000))}, messages={string.Join("|", started.Messages)}.");
            CompareRecords(new ItemStore(session.World, image).Records, before.GetProperty("allocations"));

            if (trace.GetProperty("invalid").ValueKind != JsonValueKind.Null)
            {
                byte[] unchanged = session.World.Player.Data.ToArray();
                bool refused = false;
                try { _ = session.CompleteSpellTarget(initial.Width, 0); }
                catch (ArgumentOutOfRangeException) { refused = true; }
                Require(refused && session.World.Player.Data.AsSpan().SequenceEqual(unchanged) && session.Snapshot().Targeting == "clairvoyance-spell",
                    "C2 Clairvoyance invalid target did not preserve its pending cast.");
            }

            EpisodeTwoSpellCastResult completed;
            if (trace.GetProperty("canceled").GetBoolean()) completed = session.CancelSpellTarget();
            else
            {
                JsonElement target = setup.GetProperty("target");
                completed = session.CompleteSpellTarget(target[0].GetInt32(), target[1].GetInt32());
            }
            byte[] actual = session.World.Player.Data;
            byte[] expected = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
            Require(completed.Messages.SequenceEqual(trace.GetProperty("messages").EnumerateArray().Select(item => item[1].GetString()!)) &&
                    completed.State.Targeting is null && actual.AsSpan(0x0098, 2).SequenceEqual(expected.AsSpan(0x0098, 2)) &&
                    actual.AsSpan(0x0238, 6).SequenceEqual(expected.AsSpan(0x0238, 6)) &&
                    actual.AsSpan(0x074E, 2).SequenceEqual(expected.AsSpan(0x074E, 2)) &&
                    actual.AsSpan(0x4E06, 2).SequenceEqual(expected.AsSpan(0x4E06, 2)) &&
                    actual.AsSpan(0x3D0A, 4).SequenceEqual(expected.AsSpan(0x3D0A, 4)) &&
                    actual.AsSpan(0x0CF2, 0x3000).SequenceEqual(expected.AsSpan(0x0CF2, 0x3000)),
                $"C2 Clairvoyance target result differs from native at {trace.GetProperty("name").GetString()}.");
            CompareRecords(new ItemStore(session.World, image).Records, trace.GetProperty("after").GetProperty("allocations"));
        }
    }

    static void CheckLightSpellFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-light-spell-oracle.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == LightSpellResultHash && root.GetProperty("traces").GetArrayLength() == 4,
            "C2 Light fixture identity changed.");
        foreach (JsonElement trace in root.GetProperty("traces").EnumerateArray())
        {
            JsonElement setup = trace.GetProperty("setup");
            foreach (string key in new[] { "learningSlice", "castSlice", "targetStartSlice", "dispatcherSlice", "inputDispatcherSlice", "lightEffectSlice" })
            {
                JsonElement slice = setup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 Light {key} instruction slice changed.");
            }

            RecoveredEpisodeTwoStartWorld initial = RestoreWorld(trace.GetProperty("initial"));
            var session = new EpisodeTwoStartSession(image, initial, importedPartOne: false, showPartOneStory: false);
            EpisodeTwoSpellCastResult started = session.CastSpell(2);
            byte[] pending = Convert.FromHexString(trace.GetProperty("before").GetProperty("dataSegment").GetString()!);
            Require(started.Messages.SequenceEqual(trace.GetProperty("startMessages").EnumerateArray().Select(item => item[1].GetString()!)) &&
                    started.State.Targeting == "light" && started.State.Spells.Single(spell => spell.Index == 2) is { Name: "Light", ManaCost: 1 } &&
                    session.World.Player.Data.AsSpan(0x0098, 2).SequenceEqual(pending.AsSpan(0x0098, 2)) &&
                    session.World.Player.Data.AsSpan(0x0238, 6).SequenceEqual(pending.AsSpan(0x0238, 6)) &&
                    session.World.Player.Data[0x4FCE] == pending[0x4FCE] &&
                    session.World.Player.Data.AsSpan(0x4E06, 2).SequenceEqual(pending.AsSpan(0x4E06, 2)) &&
                    session.World.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(pending.AsSpan(0x0CF2, 0x3000)),
                $"C2 Light pending state differs from native at {trace.GetProperty("name").GetString()}.");

            if (trace.GetProperty("invalid").ValueKind != JsonValueKind.Null)
            {
                byte[] unchanged = session.World.Player.Data.ToArray();
                bool refused = false;
                try { _ = session.CompleteSpellTarget(initial.Width, 0); }
                catch (ArgumentOutOfRangeException) { refused = true; }
                Require(refused && session.World.Player.Data.AsSpan().SequenceEqual(unchanged) && session.Snapshot().Targeting == "light",
                    "C2 Light invalid target did not preserve its pending cast.");
            }

            EpisodeTwoSpellCastResult completed;
            if (trace.GetProperty("canceled").GetBoolean())
                completed = session.CancelSpellTarget();
            else
            {
                JsonElement target = setup.GetProperty("target");
                completed = session.CompleteSpellTarget(target[0].GetInt32(), target[1].GetInt32());
            }
            byte[] actual = session.World.Player.Data;
            byte[] expected = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
            Require(completed.Messages.SequenceEqual(trace.GetProperty("messages").EnumerateArray().Select(item => item[1].GetString()!)) &&
                    completed.State.Targeting is null && actual.AsSpan(0x0098, 2).SequenceEqual(expected.AsSpan(0x0098, 2)) &&
                    actual.AsSpan(0x0238, 6).SequenceEqual(expected.AsSpan(0x0238, 6)) &&
                    actual.AsSpan(0x4E06, 2).SequenceEqual(expected.AsSpan(0x4E06, 2)) &&
                    actual.AsSpan(0x4D58, 8).SequenceEqual(expected.AsSpan(0x4D58, 8)) &&
                    actual.AsSpan(0x3D0A, 4).SequenceEqual(expected.AsSpan(0x3D0A, 4)) &&
                    actual.AsSpan(0x0CF2, 0x3000).SequenceEqual(expected.AsSpan(0x0CF2, 0x3000)),
                $"C2 Light target result differs from native at {trace.GetProperty("name").GetString()}.");
            CompareRecords(new ItemStore(session.World, image).Records, trace.GetProperty("after").GetProperty("allocations"));
        }
    }

    static void CheckProjectileBoltSpellFixture(NeImage image, string fixtureName, string resultHash,
        int spellIndex, int manaCost, ushort damageType, ushort damageAmount, string spellName, string targeting)
    {
        bool coldBall = spellIndex == 13;
        bool fireball = spellIndex == 28;
        bool ballLightning = spellIndex == 29;
        bool sleepMonster = spellIndex == 23;
        bool slowMonster = spellIndex == 24;
        bool hasteMonster = spellIndex == 33;
        bool teleportAway = spellIndex == 34;
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra", fixtureName));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == resultHash &&
                root.GetProperty("traces").GetArrayLength() == (teleportAway ? 5 : coldBall || fireball || ballLightning ? 3 : 2),
            $"C2 {spellName} fixture identity changed.");
        foreach (JsonElement trace in root.GetProperty("traces").EnumerateArray())
        {
            JsonElement setup = trace.GetProperty("setup");
            var sliceKeys = new List<string> { "learningSlice", "castSlice", "targetStartSlice", "dispatcherSlice", "inputDispatcherSlice",
                sleepMonster ? "sleepEffectSlice" : slowMonster ? "slowEffectSlice" : hasteMonster ? "hasteEffectSlice" : teleportAway ? "teleportAwaySlice" : "projectileEffectSlice" };
            if (teleportAway) sliceKeys.AddRange(["destinationSlice", "relocationSlice", "candidateSlice", "distanceSlice"]);
            foreach (string key in sliceKeys)
            {
                JsonElement slice = setup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 {spellName} {key} instruction slice changed.");
            }

            RecoveredEpisodeTwoStartWorld initial = RestoreWorld(trace.GetProperty("initial"));
            var session = new EpisodeTwoStartSession(image, initial, importedPartOne: false, showPartOneStory: false);
            EpisodeTwoSpellCastResult started = session.CastSpell(spellIndex);
            JsonElement before = trace.GetProperty("before");
            byte[] expectedPending = Convert.FromHexString(before.GetProperty("dataSegment").GetString()!);
            if (teleportAway)
                Require(BinaryPrimitives.ReadUInt32LittleEndian(Convert.FromHexString(trace.GetProperty("initial").GetProperty("dataSegment").GetString()!).AsSpan(0x4FCA)) ==
                        setup.GetProperty("randomSeed").GetUInt32(), "C2 Teleport Away native seed differs from initial state.");
            EpisodeTwoSpellView selected = started.State.Spells.Single(spell => spell.Index == spellIndex);
            Require(setup.GetProperty("manaCost").GetInt32() == manaCost && setup.GetProperty("castingTime").GetInt32() == 50 &&
                    started.State.Targeting == targeting && selected.CanCast &&
                    selected.Name == spellName && selected.ManaCost == manaCost &&
                    session.World.Player.Data.AsSpan(0x0098, 2).SequenceEqual(expectedPending.AsSpan(0x0098, 2)) &&
                    session.World.Player.Data.AsSpan(0x0238, 6).SequenceEqual(expectedPending.AsSpan(0x0238, 6)) &&
                    session.World.Player.Data.AsSpan(0x074E, 2).SequenceEqual(expectedPending.AsSpan(0x074E, 2)) &&
                    session.World.Player.Data.AsSpan(0x4E06, 2).SequenceEqual(expectedPending.AsSpan(0x4E06, 2)),
                $"C2 {spellName} pending target differs from native.");
            JsonElement expected = trace.GetProperty("after");
            EpisodeTwoSpellCastResult result;
            if (trace.TryGetProperty("canceled", out JsonElement canceled) && canceled.GetBoolean())
                result = session.CancelSpellTarget();
            else
            {
                if (sleepMonster || slowMonster || hasteMonster || teleportAway)
                    Require(trace.GetProperty("damageCalls").GetArrayLength() == 0, $"C2 {spellName} unexpectedly called creature damage.");
                else
                    Require(trace.GetProperty("damageCalls").EnumerateArray().Single().EnumerateArray().Select(value => value.GetUInt16())
                            .SequenceEqual(new[] { (ushort)0, (ushort)1, damageType, damageAmount }), $"C2 {spellName} native damage arguments changed.");
                byte[] pending = session.World.Player.Data.ToArray();
                bool refused = false;
                try { _ = session.CompleteSpellTarget(0, 0); }
                catch (NotSupportedException exception) when ((coldBall || fireball || ballLightning)
                    ? exception.Message.Contains("captured level-two Huge Ogre blast", StringComparison.Ordinal)
                    : sleepMonster || slowMonster || hasteMonster || teleportAway
                        ? exception.Message.Contains("captured level-two Huge Ogre", StringComparison.Ordinal)
                        : exception.Message.Contains("captured adjacent Huge Ogre", StringComparison.Ordinal)) { refused = true; }
                Require(refused && session.World.Player.Data.AsSpan().SequenceEqual(pending) && session.Snapshot().Targeting == targeting,
                    $"C2 {spellName} unsupported target did not refuse without mutation.");
                result = session.CompleteSpellTarget(setup.GetProperty("target")[0].GetInt32(), setup.GetProperty("target")[1].GetInt32());
            }
            byte[] expectedData = Convert.FromHexString(expected.GetProperty("dataSegment").GetString()!);
            int mismatch = Enumerable.Range(0, 0x5000).FirstOrDefault(index => session.World.Player.Data[index] != expectedData[index], -1);
            Require(result.Messages.SequenceEqual(trace.GetProperty("messages").EnumerateArray().Select(item => item[1].GetString()!)) &&
                    result.State.Targeting is null && mismatch < 0,
                $"C2 {spellName} result differs from native, first data mismatch {mismatch}.");
            CompareRecords(new ItemStore(session.World, image).Records, expected.GetProperty("allocations"));
            if ((coldBall || fireball || ballLightning) && setup.TryGetProperty("player", out _))
            {
                byte[] cases = File.ReadAllBytes(Path.Combine(Path.GetDirectoryName(path)!, "../../analysis/fixtures/ogre-splash.json"));
                Require(Convert.ToHexStringLower(SHA256.HashData(cases)) == "fa13a76e09637b2bf71c4a0bc6144998eb2b63b7c834118111adea4306ced0ce",
                    "C2 Ogre splash fixture changed.");
                using var probes = JsonDocument.Parse(cases);
                foreach (var probe in probes.RootElement.EnumerateArray().Where(p => p.GetProperty("index").GetInt32() == spellIndex))
                {
                    var encounter = RestoreWorld(trace.GetProperty("initial"));
                    ushort hp = probe.GetProperty("hp").GetUInt16();
                    ItemStore.Put(encounter.Player.Data, 0x4e02, hp);
                    ItemStore.Put(encounter.Player.Data, 0x4e04, 36);
                    ItemStore.Put(encounter.Player.Data, 0x4e06, 21);
                    ItemStore.Put(encounter.Player.Data, 0x4e08, 21);
                    BinaryPrimitives.WriteInt16LittleEndian(encounter.Player.Data.AsSpan(0x4a1e + 2 * probe.GetProperty("resistance").GetInt32()),
                        probe.GetProperty("modifier").GetInt16());
                    var replay = new EpisodeTwoStartSession(image, encounter, importedPartOne: false, showPartOneStory: false);
                    replay.CastSpell(spellIndex);
                    var hit = replay.CompleteSpellTarget(1, 13);
                    ushort move = probe.GetProperty("move").GetUInt16();
                    if (move != 0)
                    {
                        ushort follow = probe.GetProperty("follow").GetUInt16();
                        if (follow != 0)
                        {
                            Require(replay.Move(move).Moved, $"C2 {spellName} retreat {move} failed.");
                            move = follow;
                        }
                        var saved = EpisodeTwoApplicationSaveRecovery.CreateCold(image, replay.EncodeApplicationSave());
                        var step = replay.Move(move);
                        var resumed = new EpisodeTwoStartSession(image, saved).Move(move);
                        Require(step.Moved && resumed.Moved && resumed.State.Map.SequenceEqual(step.State.Map) &&
                                resumed.State.Clock == step.State.Clock && resumed.State.Health == step.State.Health &&
                                Convert.ToHexStringLower(SHA256.HashData(replay.World.Player.Data.AsSpan(0, 0x5000))) == probe.GetProperty("data").GetString() &&
                                EpisodeTwoStartSession.HashWorldHeap(replay.World) == probe.GetProperty("heap").GetString(),
                            $"C2 {spellName} pursuit move {move} differs from CASTLE2.");
                        if (probe.TryGetProperty("branches", out var branches))
                        {
                            byte[] checkpoint = replay.EncodeApplicationSave();
                            foreach (var branch in branches.EnumerateObject())
                            {
                                ushort action = ushort.Parse(branch.Name);
                                var live = new EpisodeTwoStartSession(image, replay.World, importedPartOne: false, showPartOneStory: false);
                                var third = live.Move(action);
                                var cold = new EpisodeTwoStartSession(image, EpisodeTwoApplicationSaveRecovery.CreateCold(image, checkpoint)).Move(action);
                                Require(third.Moved == branch.Value[0].GetBoolean() && cold.Moved == third.Moved &&
                                        cold.State.Map.SequenceEqual(third.State.Map) && cold.State.Clock == third.State.Clock &&
                                        cold.State.Health == third.State.Health && cold.Message == third.Message &&
                                        Convert.ToHexStringLower(SHA256.HashData(live.World.Player.Data.AsSpan(0, 0x5000))) == branch.Value[1].GetString() &&
                                        EpisodeTwoStartSession.HashWorldHeap(live.World) == branch.Value[2].GetString(),
                                    $"C2 {spellName} third move {action} after {probe.GetProperty("move")},{follow} differs from CASTLE2.");
                                if (!third.Moved) continue;
                                // Keep the fresh origin from before targeting when saving the third step.
                                var savedPath = new EpisodeTwoStartSession(image, EpisodeTwoApplicationSaveRecovery.CreateCold(image, checkpoint));
                                Require(savedPath.Move(action).Moved, "C2 third step failed before saving.");
                                byte[] beforeTurn = savedPath.EncodeApplicationSave();
                                using var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                                foreach (var direction in branch.Value[3].EnumerateArray())
                                {
                                    ushort fourth = direction.GetUInt16();
                                    var turn = new EpisodeTwoStartSession(image, live.World, importedPartOne: false, showPartOneStory: false);
                                    var next = turn.Move(fourth);
                                    var resumedTurn = new EpisodeTwoStartSession(image, EpisodeTwoApplicationSaveRecovery.CreateCold(image, beforeTurn));
                                    var loadedTurn = resumedTurn.Move(fourth);
                                    if (probe.GetProperty("move").GetInt32() == 3 && follow == 5 && action == 6 && fourth == 7)
                                    {
                                        var reloaded = EpisodeTwoApplicationSaveRecovery.CreateCold(image, resumedTurn.EncodeApplicationSave());
                                        var scene = EpisodeTwoSceneGraphicsRecovery.ReadExecutableScene(image, reloaded, 2);
                                        SceneDraw[] tile = [new(1, 0x9200, 32, 448, 32, 32), new(2, 79, 32, 448, 32, 32),
                                            new(2, 318, 32, 448, 32, 32)];
                                        Require(scene != null && scene.Operations.Where(op => op.X == 32 && op.Y == 448).SequenceEqual(tile.Concat(tile)),
                                            "C2 reloaded Ogre obscured the floor item repaint.");
                                    }
                                    Require(next.Moved == loadedTurn.Moved && next.Message == loadedTurn.Message &&
                                            next.State.Clock == loadedTurn.State.Clock && next.State.Health == loadedTurn.State.Health &&
                                            next.State.Map.SequenceEqual(loadedTurn.State.Map), $"C2 {spellName} fourth move {fourth} changed after reload.");
                                    digest.AppendData(turn.World.Player.Data.AsSpan(0, 0x5000));
                                    digest.AppendData(Convert.FromHexString(EpisodeTwoStartSession.HashWorldHeap(turn.World)));
                                    digest.AppendData(System.Text.Encoding.UTF8.GetBytes(next.Message ?? ""));
                                }
                                Require(Convert.ToHexStringLower(digest.GetHashAndReset()) == branch.Value[4].GetString(),
                                    $"C2 {spellName} Ogre turn after {probe.GetProperty("move")},{follow},{action} differs from CASTLE2.");
                            }
                        }
                        continue;
                    }
                    Require(hit.Messages.SequenceEqual(probe.GetProperty("messages").EnumerateArray().Select(m => m.GetString())) &&
                            Convert.ToHexStringLower(SHA256.HashData(replay.World.Player.Data.AsSpan(0, 0x5000))) == probe.GetProperty("data").GetString() &&
                            EpisodeTwoStartSession.HashWorldHeap(replay.World) == probe.GetProperty("heap").GetString(),
                        $"C2 {spellName} splash at {hp} HP differs from CASTLE2.");
                    if (hit.State.Health > 0)
                    {
                        byte[] save = replay.EncodeApplicationSave();
                        var restored = EpisodeTwoApplicationSaveRecovery.CreateCold(image, save);
                        var loaded = new EpisodeTwoStartSession(image, restored).Snapshot();
                        Require(loaded.Health == hit.State.Health && loaded.Mana == hit.State.Mana &&
                                loaded.Clock == hit.State.Clock && loaded.Map.SequenceEqual(hit.State.Map) &&
                                loaded.Equipment!.Select(g => (g.Name, g.CanRemove)).SequenceEqual(hit.State.Equipment!.Select(g => (g.Name, g.CanRemove))) &&
                                ItemStore.Word(restored.Player.Data, 0x4fce) == 0,
                            $"C2 fresh character changed after saving {spellName} at {hp} HP.");
                    }
                }
            }
        }
        Console.WriteLine(ballLightning
            ? "PASS C2 Ball Lightning: native Huge Ogre hit, player splash, pursuit/retaliation and Escape cancellation; other targets refuse atomically."
            : fireball
            ? "PASS C2 Fireball: native Huge Ogre hit, player splash, pursuit/retaliation and Escape cancellation; other targets refuse atomically."
            : slowMonster
            ? "PASS C2 Slow Monster: native Ogre speed status, type-0x8d local effect, pursuit and Escape cancellation; other targets refuse atomically."
            : hasteMonster
            ? "PASS C2 Haste Monster: native Ogre speed status, type-0x8e local effect, double turn and Escape cancellation; other targets refuse atomically."
            : teleportAway
            ? "PASS C2 Teleport Away: native Ogre relocation, clock/RNG, and Escape cancellation; other targets refuse atomically."
            : coldBall
            ? "PASS C2 Cold Ball: native cold hit, player splash, Ogre pursuit/retaliation and Escape cancellation; other targets refuse atomically."
            : sleepMonster
                ? "PASS C2 Sleep Monster: native Ogre sleep flag, local effect, elapsed actor clocks and Escape cancellation; other targets refuse atomically."
            : $"PASS C2 {spellName}: native learned/cast, adjacent Huge Ogre hit/retaliation and Escape cancellation; other targets refuse atomically.");
    }

    static void CheckCloneMonsterSpellFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-clone-monster-spell-oracle.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == CloneMonsterSpellResultHash && root.GetProperty("traces").GetArrayLength() == 5,
            "C2 Clone Monster fixture identity changed.");
        foreach (JsonElement trace in root.GetProperty("traces").EnumerateArray())
        {
            JsonElement setup = trace.GetProperty("setup");
            foreach (string key in new[] { "learningSlice", "castSlice", "targetStartSlice", "dispatcherSlice", "cloneSlice", "creationSlice", "candidateSlice", "candidateOffsetSlice", "wakeSlice", "inputDispatcherSlice" })
            {
                JsonElement slice = setup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 Clone Monster {key} instruction slice changed.");
            }

            RecoveredEpisodeTwoStartWorld initial = RestoreWorld(trace.GetProperty("initial"));
            var session = new EpisodeTwoStartSession(image, initial, importedPartOne: false, showPartOneStory: false);
            EpisodeTwoSpellCastResult started = session.CastSpell(35);
            JsonElement before = trace.GetProperty("before");
            byte[] expectedPending = Convert.FromHexString(before.GetProperty("dataSegment").GetString()!);
            byte[] actualPending = session.World.Player.Data;
            Require(started.State.Targeting == "clone-monster" && started.State.Spells.Single(spell => spell.Index == 35) is { Name: "Clone Monster", ManaCost: 9, CanCast: true } &&
                    actualPending.AsSpan(0x0098, 2).SequenceEqual(expectedPending.AsSpan(0x0098, 2)) &&
                    actualPending.AsSpan(0x0238, 6).SequenceEqual(expectedPending.AsSpan(0x0238, 6)) &&
                    actualPending.AsSpan(0x074E, 2).SequenceEqual(expectedPending.AsSpan(0x074E, 2)) &&
                    actualPending.AsSpan(0x4E06, 2).SequenceEqual(expectedPending.AsSpan(0x4E06, 2)),
                "C2 Clone Monster pending target differs from native.");

            EpisodeTwoSpellCastResult result;
            if (trace.GetProperty("canceled").GetBoolean()) result = session.CancelSpellTarget();
            else
            {
                byte[] unchanged = actualPending.ToArray();
                bool refused = false;
                try { _ = session.CompleteSpellTarget(0, 0); }
                catch (NotSupportedException exception) when (exception.Message.Contains("captured level-two Huge Ogre", StringComparison.Ordinal)) { refused = true; }
                Require(refused && session.World.Player.Data.AsSpan().SequenceEqual(unchanged) && session.Snapshot().Targeting == "clone-monster",
                    "C2 Clone Monster unsupported target did not refuse without mutation.");
                result = session.CompleteSpellTarget(setup.GetProperty("target")[0].GetInt32(), setup.GetProperty("target")[1].GetInt32());
            }
            byte[] expected = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
            int mismatch = Enumerable.Range(0, 0x5000).FirstOrDefault(index => session.World.Player.Data[index] != expected[index], -1);
            Require(result.Messages.SequenceEqual(trace.GetProperty("messages").EnumerateArray().Select(item => item[1].GetString()!)) &&
                    result.State.Targeting is null && mismatch < 0,
                $"C2 Clone Monster result differs from native, first data mismatch {mismatch}.");
            CompareRecords(new ItemStore(session.World, image).Records, trace.GetProperty("after").GetProperty("allocations"));
        }
        Console.WriteLine("PASS C2 Clone Monster: native Ogre wake, adjacent copy creation, heap/map allocation, pursuit clock and Escape; other targets refuse atomically.");
    }

    static void CheckTransmogrifyMonsterSpellFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-transmogrify-monster-spell-oracle.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == TransmogrifyMonsterSpellResultHash &&
                root.GetProperty("traces").GetArrayLength() == 6,
            "C2 Transmogrify Monster fixture identity changed.");
        foreach (JsonElement trace in root.GetProperty("traces").EnumerateArray())
        {
            JsonElement setup = trace.GetProperty("setup");
            foreach (string key in new[] { "learningSlice", "castSlice", "targetStartSlice", "dispatcherSlice", "transmogrifySlice", "selectionSlice", "creationSlice", "wakeSlice", "inputDispatcherSlice" })
            {
                JsonElement slice = setup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 Transmogrify Monster {key} instruction slice changed.");
            }

            RecoveredEpisodeTwoStartWorld initial = RestoreWorld(trace.GetProperty("initial"));
            var session = new EpisodeTwoStartSession(image, initial, importedPartOne: false, showPartOneStory: false);
            EpisodeTwoSpellCastResult started = session.CastSpell(31);
            JsonElement before = trace.GetProperty("before");
            byte[] expectedPending = Convert.FromHexString(before.GetProperty("dataSegment").GetString()!);
            byte[] actualPending = session.World.Player.Data;
            Require(started.Messages.SequenceEqual(trace.GetProperty("startMessages").EnumerateArray().Select(item => item[1].GetString()!)) &&
                    started.State.Targeting == "transmogrify-monster" &&
                    started.State.Spells.Single(spell => spell.Index == 31) is { Name: "Transmogrify Monster", ManaCost: 9, CanCast: true } &&
                    actualPending.AsSpan(0x0098, 2).SequenceEqual(expectedPending.AsSpan(0x0098, 2)) &&
                    actualPending.AsSpan(0x0238, 6).SequenceEqual(expectedPending.AsSpan(0x0238, 6)) &&
                    actualPending.AsSpan(0x074E, 2).SequenceEqual(expectedPending.AsSpan(0x074E, 2)) &&
                    actualPending.AsSpan(0x4E06, 2).SequenceEqual(expectedPending.AsSpan(0x4E06, 2)) &&
                    actualPending.AsSpan(0x3D0A, 4).SequenceEqual(expectedPending.AsSpan(0x3D0A, 4)),
                $"C2 Transmogrify Monster pending target differs from native at seed {setup.GetProperty("randomSeed").GetUInt32():x8}.");
            CompareRecords(new ItemStore(session.World, image).Records, before.GetProperty("allocations"));

            var cancel = new EpisodeTwoStartSession(image, RestoreWorld(trace.GetProperty("initial")), importedPartOne: false, showPartOneStory: false);
            var pending = cancel.CastSpell(31);
            var aborted = cancel.CancelSpellTarget();
            Require(aborted.State.Targeting is null && aborted.State.Clock == pending.State.Clock &&
                    aborted.State.Mana == pending.State.Mana && aborted.Messages.SequenceEqual(["Command Aborted."]),
                "C2 Transmogrify cancellation must clear targeting without advancing the turn.");

            var lowMana = new EpisodeTwoStartSession(image, RestoreWorld(trace.GetProperty("initial")), importedPartOne: false, showPartOneStory: false);
            BinaryPrimitives.WriteInt16LittleEndian(lowMana.World.Player.Data.AsSpan(0x4E06), 5);
            byte[] lowManaBefore = lowMana.World.Player.Data.ToArray();
            bool lowManaRefused = false;
            try { _ = lowMana.CastSpell(31, continueOverdraw: true); }
            catch (NotSupportedException exception) when (exception.Message.Contains("low-mana overdraw", StringComparison.Ordinal)) { lowManaRefused = true; }
            Require(lowManaRefused && lowMana.World.Player.Data.AsSpan().SequenceEqual(lowManaBefore) && lowMana.Snapshot().Targeting is null,
                "C2 Transmogrify Monster low-mana overdraw did not refuse without mutation.");

            byte[] unchanged = actualPending.ToArray();
            bool refused = false;
            try { _ = session.CompleteSpellTarget(0, 0); }
            catch (NotSupportedException exception) when (exception.Message.Contains("captured level-two Huge Ogre", StringComparison.Ordinal)) { refused = true; }
            Require(refused && session.World.Player.Data.AsSpan().SequenceEqual(unchanged) && session.Snapshot().Targeting == "transmogrify-monster",
                "C2 Transmogrify Monster unsupported target did not refuse without mutation.");

            BinaryPrimitives.WriteUInt32LittleEndian(session.World.Player.Data.AsSpan(0x4FCA), 0);
            bool speciesRefused = false;
            try { _ = session.CompleteSpellTarget(setup.GetProperty("target")[0].GetInt32(), setup.GetProperty("target")[1].GetInt32()); }
            catch (NotSupportedException exception) when (exception.Message.Contains("uncaptured replacement species", StringComparison.Ordinal)) { speciesRefused = true; }
            BinaryPrimitives.WriteUInt32LittleEndian(session.World.Player.Data.AsSpan(0x4FCA), setup.GetProperty("randomSeed").GetUInt32());
            Require(speciesRefused && session.World.Player.Data.AsSpan().SequenceEqual(unchanged) && session.Snapshot().Targeting == "transmogrify-monster",
                "C2 Transmogrify Monster unsupported species did not refuse without mutation.");

            EpisodeTwoSpellCastResult result = session.CompleteSpellTarget(setup.GetProperty("target")[0].GetInt32(), setup.GetProperty("target")[1].GetInt32());
            byte[] expected = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
            int mismatch = Enumerable.Range(0, 0x5000).FirstOrDefault(index => session.World.Player.Data[index] != expected[index], -1);
            Require(result.Messages.SequenceEqual(trace.GetProperty("messages").EnumerateArray().Select(item => item[1].GetString()!)) &&
                    result.State.Targeting is null && mismatch < 0,
                $"C2 Transmogrify Monster result differs from native at seed {setup.GetProperty("randomSeed").GetUInt32():x8}, first data mismatch {mismatch}.");
            CompareRecords(new ItemStore(session.World, image).Records, trace.GetProperty("after").GetProperty("allocations"));
        }
        Console.WriteLine("PASS C2 Transmogrify Monster: native four-cell target, random species selection, health carry-over, map-object retargeting, scheduler list/replacement clock and six native seeds; other targets and species refuse atomically.");
    }

    static void CheckMagicArrowSpellFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-magic-arrow-spell-oracle.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == MagicArrowSpellResultHash && root.GetProperty("traces").GetArrayLength() == 8,
            "C2 Magic Arrow fixture identity changed.");
        foreach (JsonElement trace in root.GetProperty("traces").EnumerateArray())
        {
            JsonElement setup = trace.GetProperty("setup");
            JsonElement damageCalls = trace.GetProperty("damageCalls");
            bool creatureTrace = trace.GetProperty("name").GetString() is "adjacent-huge-ogre" or "adjacent-rat-man" or "cancel";
            Require(creatureTrace
                    ? damageCalls.GetArrayLength() == 1 && damageCalls[0].EnumerateArray().Select(value => value.GetUInt16())
                        .SequenceEqual(new ushort[] { 0, 1, 19, 6 })
                    : damageCalls.GetArrayLength() == 0,
                "C2 Magic Arrow native damage call arguments differ from its captured creature target.");
            foreach (string key in new[] { "learningSlice", "castSlice", "targetStartSlice", "dispatcherSlice", "inputDispatcherSlice", "magicArrowEffectSlice" })
            {
                JsonElement slice = setup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 Magic Arrow {key} instruction slice changed.");
            }

            RecoveredEpisodeTwoStartWorld initial = RestoreWorld(trace.GetProperty("initial"));
            var session = new EpisodeTwoStartSession(image, initial, importedPartOne: false, showPartOneStory: false);
            EpisodeTwoSpellCastResult started = session.CastSpell(3);
            JsonElement before = trace.GetProperty("before");
            byte[] expectedPending = Convert.FromHexString(before.GetProperty("dataSegment").GetString()!);
            byte[] actualPending = session.World.Player.Data;
            Require(setup.GetProperty("manaCost").GetInt32() == 1 && setup.GetProperty("castingTime").GetInt32() == 50 &&
                    started.Messages.SequenceEqual(trace.GetProperty("startMessages").EnumerateArray().Select(item => item[1].GetString()!)) &&
                    started.State.Targeting == "magic-arrow" && started.State.Spells.Single(spell => spell.Index == 3) is { Name: "Magic Arrow", ManaCost: 1, CanCast: true } &&
                    actualPending.AsSpan(0x0098, 2).SequenceEqual(expectedPending.AsSpan(0x0098, 2)) &&
                    actualPending.AsSpan(0x0238, 6).SequenceEqual(expectedPending.AsSpan(0x0238, 6)) &&
                    actualPending.AsSpan(0x074E, 2).SequenceEqual(expectedPending.AsSpan(0x074E, 2)) &&
                    actualPending.AsSpan(0x4E06, 2).SequenceEqual(expectedPending.AsSpan(0x4E06, 2)) &&
                    actualPending.AsSpan(0x3D0A, 4).SequenceEqual(expectedPending.AsSpan(0x3D0A, 4)) &&
                    actualPending.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedPending.AsSpan(0x0CF2, 0x3000)),
                $"C2 Magic Arrow pending state differs from native at {trace.GetProperty("name").GetString()}.");
            CompareRecords(new ItemStore(session.World, image).Records, before.GetProperty("allocations"));

            if (trace.GetProperty("invalid").ValueKind != JsonValueKind.Null)
            {
                byte[] unchanged = actualPending.ToArray();
                bool invalidRefused = false;
                try { _ = session.CompleteSpellTarget(initial.Width, 0); }
                catch (ArgumentOutOfRangeException) { invalidRefused = true; }
                Require(invalidRefused && session.World.Player.Data.AsSpan().SequenceEqual(unchanged) && session.Snapshot().Targeting == "magic-arrow",
                    "C2 Magic Arrow invalid target changed its pending cast.");
            }

            if (!trace.GetProperty("canceled").GetBoolean())
            {
                byte[] unchanged = actualPending.ToArray();
                JsonElement target = setup.GetProperty("mapTarget");
                try
                {
                    EpisodeTwoSpellCastResult completed = session.CompleteSpellTarget(target[0].GetInt32(), target[1].GetInt32());
                    byte[] expectedTarget = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
                    string[] expectedMessages = trace.GetProperty("messages").EnumerateArray().Select(item => item[1].GetString()!).ToArray();
                    int mismatch = Enumerable.Range(0, 0x5000).FirstOrDefault(index => session.World.Player.Data[index] != expectedTarget[index], -1);
                    Require(completed.Messages.SequenceEqual(expectedMessages) && completed.State.Targeting is null &&
                            mismatch < 0,
                        $"C2 Magic Arrow target result differs from native at {trace.GetProperty("name").GetString()}: messages {string.Join("|", completed.Messages)} vs {string.Join("|", expectedMessages)}, first data mismatch {mismatch}.");
                    CompareRecords(new ItemStore(session.World, image).Records, trace.GetProperty("after").GetProperty("allocations"));
                }
                catch (NotSupportedException ex)
                {
                    string name = trace.GetProperty("name").GetString()!;
                    bool expectedRefusal = name is "adjacent-huge-ogre" or "adjacent-rat-man"
                        ? ex.Message.Contains("creature-target", StringComparison.Ordinal) || name == "adjacent-rat-man" && ex.Message.Contains("captured adjacent level-two state", StringComparison.Ordinal)
                        : ex.Message.Contains("inactive, non-waking", StringComparison.Ordinal);
                    var actualRecords = new ItemStore(session.World, image).Records;
                    JsonElement beforeRecords = before.GetProperty("allocations");
                    bool recordsUnchanged = actualRecords.Count == beforeRecords.GetArrayLength() && beforeRecords.EnumerateArray().All(record =>
                    {
                        ushort handle = record.GetProperty("handle").GetUInt16();
                        return actualRecords.TryGetValue(handle, out byte[]? raw) && raw.SequenceEqual(Convert.FromHexString(record.GetProperty("hex").GetString()!));
                    });
                    Require(expectedRefusal && session.World.Player.Data.AsSpan().SequenceEqual(unchanged) &&
                            session.Snapshot().Targeting == "magic-arrow" && recordsUnchanged,
                        $"C2 Magic Arrow target at {name} unexpectedly refused or mutated state: {ex.Message}");
                }
                continue;
            }

            EpisodeTwoSpellCastResult canceled = session.CancelSpellTarget();
            byte[] expected = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
            byte[] actual = session.World.Player.Data;
            Require(canceled.Messages.SequenceEqual(trace.GetProperty("messages").EnumerateArray().Select(item => item[1].GetString()!)) &&
                    canceled.State.Targeting is null && actual.AsSpan(0x0098, 2).SequenceEqual(expected.AsSpan(0x0098, 2)) &&
                    actual.AsSpan(0x0238, 6).SequenceEqual(expected.AsSpan(0x0238, 6)) &&
                    actual.AsSpan(0x074E, 2).SequenceEqual(expected.AsSpan(0x074E, 2)) &&
                    actual.AsSpan(0x4E06, 2).SequenceEqual(expected.AsSpan(0x4E06, 2)) &&
                    actual.AsSpan(0x3D0A, 4).SequenceEqual(expected.AsSpan(0x3D0A, 4)),
                "C2 Magic Arrow cancellation differs from native.");
            CompareRecords(new ItemStore(session.World, image).Records, trace.GetProperty("after").GetProperty("allocations"));
        }
        Console.WriteLine("PASS C2 Magic Arrow cast and target: native pending, cancellation, floor outcomes, adjacent Huge Ogre and Rat-Man hits/retaliation, exact time/RNG/records; other creature targets refuse atomically.");
    }

    static void CheckCreateTrapsSpellFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-create-traps-spell-oracle.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == CreateTrapsSpellResultHash &&
                root.GetProperty("traces").GetArrayLength() == 6,
            "C2 Create Traps spell-cast fixture identity changed.");
        foreach (JsonElement trace in root.GetProperty("traces").EnumerateArray())
        {
            JsonElement setup = trace.GetProperty("setup");
            Require(setup.GetProperty("spellIndex").GetInt32() == 32 && setup.GetProperty("manaCost").GetInt32() == 9 &&
                    setup.GetProperty("castingTime").GetInt32() == 50 && trace.GetProperty("nativeReturn").GetInt32() == 1,
                "C2 native Create Traps setup or result changed.");
            foreach (string key in new[] { "learningSlice", "castSlice", "dispatcherSlice", "trapHandlerSlice", "trapTypeSlice", "trapCreateSlice", "neighborSlice" })
            {
                JsonElement slice = setup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 native Create Traps {key} instruction slice changed.");
            }
            int level = setup.GetProperty("levelIndex").GetInt32();
            int expectedTraps = level == 3 ? (setup.GetProperty("player")[0].GetInt32() == 12 ? 4 : 1) : 0;
            Require(trace.GetProperty("traps").GetArrayLength() == expectedTraps &&
                    trace.GetProperty("messages").GetArrayLength() == 1,
                "C2 native Create Traps trap count or message changed.");
            RecoveredEpisodeTwoStartWorld world = RestoreWorld(trace.GetProperty("initial"));
            var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
            EpisodeTwoSpellView spell = session.Snapshot().Spells.Single(item => item.Index == 32);
            if (level == 2)
            {
                Require(spell.Name == "Create Traps" && spell.ManaCost == 9 && spell.CanCast,
                    "C2 level-two Create Traps is not exposed as castable.");
                EpisodeTwoSpellCastResult lucky = session.CastSpell(32);
                world = session.World;
                byte[] luckyExpectedData = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
                Require(lucky.Messages.SequenceEqual(new[] { "You feel lucky for some reason!" }) &&
                        world.Player.Data.AsSpan(0, 0x5000).SequenceEqual(luckyExpectedData.AsSpan(0, 0x5000)),
                    "C2 managed level-two Create Traps cast differs from native.");
                CompareRecords(new ItemStore(world, image).Records, trace.GetProperty("after").GetProperty("allocations"));
                continue;
            }
            if (level != 3)
            {
                Require(!spell.CanCast, "C2 Create Traps remained castable on the captured type-three level.");
                byte[] guardedData = world.Player.Data.ToArray();
                var guardedRecords = new ItemStore(world, image).Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
                bool refused = false;
                try { _ = session.CastSpell(32); }
                catch (NotSupportedException ex) when (ex.Message.Contains("type-two level descriptor", StringComparison.Ordinal)) { refused = true; }
                var unchanged = new ItemStore(session.World, image).Records;
                Require(refused && session.World.Player.Data.AsSpan().SequenceEqual(guardedData) &&
                        unchanged.Count == guardedRecords.Count && guardedRecords.All(pair =>
                            unchanged.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)),
                    "C2 Create Traps type-three level did not refuse before mutation.");
                continue;
            }
            Require(spell.Name == "Create Traps" && spell.ManaCost == 9 && spell.CanCast,
                "C2 learned Create Traps is not exposed as castable.");
            EpisodeTwoSpellCastResult result = session.CastSpell(32);
            world = session.World;
            byte[] expectedData = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
            Require(result.Messages.SequenceEqual(new[] { "You feel endangered!!" }) &&
                    world.Player.Data.AsSpan(0, 0x5000).SequenceEqual(expectedData.AsSpan(0, 0x5000)),
                "C2 managed Create Traps map, allocation table, mana, time or RNG differs from native.");
            CompareRecords(new ItemStore(world, image).Records, trace.GetProperty("after").GetProperty("allocations"));

            RecoveredEpisodeTwoStartWorld noFloor = RestoreWorld(trace.GetProperty("initial"));
            noFloor.Player.Data[0x4E23] = 12; noFloor.Player.Data[0x4E22] = 1;
            byte[] noFloorData = noFloor.Player.Data.ToArray();
            var noFloorRecords = new ItemStore(noFloor, image).Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            var noFloorSession = new EpisodeTwoStartSession(image, noFloor, importedPartOne: false, showPartOneStory: false);
            bool noFloorRefused = false;
            try { _ = noFloorSession.CastSpell(32); }
            catch (NotSupportedException ex) when (ex.Message.Contains("at least one adjacent recovered floor cell", StringComparison.Ordinal)) { noFloorRefused = true; }
            var noFloorAfter = new ItemStore(noFloorSession.World, image).Records;
            Require(noFloorRefused && noFloorSession.World.Player.Data.AsSpan().SequenceEqual(noFloorData) &&
                    noFloorAfter.Count == noFloorRecords.Count && noFloorRecords.All(pair =>
                        noFloorAfter.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)),
                "C2 Create Traps with no adjacent floor did not refuse before mutation.");
        }
    }

    static void CheckSpellOverdrawFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-spell-overdraw-oracle.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == SpellOverdrawResultHash && root.GetProperty("traces").GetArrayLength() == 4,
            "C2 spell-overdraw fixture identity changed.");
        foreach (JsonElement trace in root.GetProperty("traces").EnumerateArray())
        {
            JsonElement setup = trace.GetProperty("setup");
            foreach (string key in new[] { "castSlice", "effectSlice", "timeSlice" })
            {
                JsonElement slice = setup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 overdraw {key} instruction slice changed.");
            }
            bool accepted = setup.GetProperty("dialogResponse").GetInt32() != 7;
            Require(trace.GetProperty("dialogCalls").GetArrayLength() == 1 &&
                    trace.GetProperty("dialogCalls")[0].GetProperty("response").GetInt32() == setup.GetProperty("dialogResponse").GetInt32() &&
                    trace.GetProperty("dialogCalls")[0].GetProperty("text").GetString() == "Cast Spell" &&
                    trace.GetProperty("dialogCalls")[0].GetProperty("caption").GetString() == "You don't have enough mana.  Casting this spell may damage your health. Continue?" &&
                    trace.GetProperty("nativeReturn").GetInt32() == (accepted ? (trace.GetProperty("name").GetString() == "accepted-fatal-constitution-loss" ? 0 : 1) : 7),
                $"C2 overdraw native confirmation outcome changed at {trace.GetProperty("name").GetString()}.");
            string[] expectedMessages = trace.GetProperty("statusCalls").EnumerateArray().Select(call => call[1].GetString()!).ToArray();
            RecoveredEpisodeTwoStartWorld world = RestoreWorld(trace.GetProperty("before"));
            int? initialHealth = setup.GetProperty("initialHealth").ValueKind == JsonValueKind.Null ? null : setup.GetProperty("initialHealth").GetInt32();
            int? initialMaximumHealth = setup.GetProperty("initialMaximumHealth").ValueKind == JsonValueKind.Null ? null : setup.GetProperty("initialMaximumHealth").GetInt32();
            int? initialConstitution = setup.GetProperty("initialConstitution").ValueKind == JsonValueKind.Null ? null : setup.GetProperty("initialConstitution").GetInt32();
            if (initialHealth is int health) ItemStore.Put(world.Player.Data, 0x4E02, (ushort)health);
            if (initialMaximumHealth is int maximumHealth) ItemStore.Put(world.Player.Data, 0x4E04, (ushort)maximumHealth);
            if (initialConstitution is int constitution)
            {
                world.Player.Data[0x4DEE + 2] = world.Player.Data[0x4DF2 + 2] = (byte)constitution;
            }
            var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
            EpisodeTwoSpellView spell = session.Snapshot().Spells.Single(item => item.Index == 0);
            Require(spell.CanCast && spell.ManaCost == 1 && spell.Name == "Heal Minor Wounds",
                "C2 overdraw spell is not offered for confirmation when mana is insufficient.");
            EpisodeTwoSpellCastResult result = session.CastSpell(0, continueOverdraw: accepted);
            byte[] actual = session.World.Player.Data;
            byte[] expected = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
            Require(result.Messages.SequenceEqual(expectedMessages) &&
                    actual.AsSpan(0x3D0A, 4).SequenceEqual(expected.AsSpan(0x3D0A, 4)) &&
                    actual.AsSpan(0x4D5C, 3).SequenceEqual(expected.AsSpan(0x4D5C, 3)) &&
                    actual.AsSpan(0x4DEE, 0x14).SequenceEqual(expected.AsSpan(0x4DEE, 0x14)) &&
                    actual.AsSpan(0x4E02, 8).SequenceEqual(expected.AsSpan(0x4E02, 8)) &&
                    actual.AsSpan(0x4FCA, 4).SequenceEqual(expected.AsSpan(0x4FCA, 4)) &&
                    actual[0x4FCE] == expected[0x4FCE] && actual.AsSpan(0x4E94, 80).SequenceEqual(expected.AsSpan(0x4E94, 80)) &&
                    actual.AsSpan(0x0CF2, 0x3000).SequenceEqual(expected.AsSpan(0x0CF2, 0x3000)),
                $"C2 managed spell overdraw differs from native at {trace.GetProperty("name").GetString()}.");
            CompareRecords(new ItemStore(session.World, image).Records, trace.GetProperty("after").GetProperty("allocations"));
        }

        JsonElement acceptedTrace = root.GetProperty("traces")[1];
        RecoveredEpisodeTwoStartWorld missingConfirmationWorld = RestoreWorld(acceptedTrace.GetProperty("before"));
        byte[] before = missingConfirmationWorld.Player.Data.ToArray();
        var missingConfirmation = new EpisodeTwoStartSession(image, missingConfirmationWorld, importedPartOne: false, showPartOneStory: false);
        bool refused = false;
        try { _ = missingConfirmation.CastSpell(0); }
        catch (NotSupportedException ex) when (ex.Message == "C2 spell overdraw requires confirmation.") { refused = true; }
        Require(refused && missingConfirmation.World.Player.Data.AsSpan().SequenceEqual(before),
            "C2 overdraw without a user answer did not refuse atomically.");
    }

    static void CheckLevitationSpellCastFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-levitation-spell-cast-oracle.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == LevitationSpellCastResultHash &&
                root.GetProperty("traces").GetArrayLength() == 1,
            "C2 Levitation spell-cast fixture identity changed.");
        JsonElement trace = root.GetProperty("traces")[0], setup = trace.GetProperty("setup");
        foreach (string key in new[] { "learningSlice", "castSlice", "effectDispatcherSlice", "effectSlice", "timedEffectSlice" })
        {
            JsonElement slice = setup.GetProperty(key);
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 native Levitation {key} instruction slice changed.");
        }
        Require(trace.GetProperty("nativeReturn").GetInt32() == 1 &&
                trace.GetProperty("statusCalls")[0][1].GetString() == "You float into the air!",
            "C2 native Levitation cast result changed.");
        RecoveredEpisodeTwoStartWorld world = RestoreWorld(trace.GetProperty("before"));
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        EpisodeTwoSpellView spell = session.Snapshot().Spells.Single(item => item.Index == 11);
        Require(spell.Name == "Levitation" && spell.ManaCost == 3 && spell.CanCast,
            "C2 learned Levitation is not exposed as castable.");
        EpisodeTwoSpellCastResult result = session.CastSpell(11);
        world = session.World;
        byte[] expectedData = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
        byte[] data = world.Player.Data;
        Require(result.Messages.SequenceEqual(new[] { "You float into the air!" }) &&
                data.AsSpan(0x3D0A, 4).SequenceEqual(expectedData.AsSpan(0x3D0A, 4)) &&
                data.AsSpan(0x4D5C, 3).SequenceEqual(expectedData.AsSpan(0x4D5C, 3)) &&
                data.AsSpan(0x4E06, 2).SequenceEqual(expectedData.AsSpan(0x4E06, 2)) &&
                data.AsSpan(0x4A34, 2).SequenceEqual(expectedData.AsSpan(0x4A34, 2)) &&
                data.AsSpan(0x4F1E, 10).SequenceEqual(expectedData.AsSpan(0x4F1E, 10)) &&
                data.AsSpan(0x4FCA, 4).SequenceEqual(expectedData.AsSpan(0x4FCA, 4)),
            "C2 managed Levitation mana, timed effect, clock, calendar, RNG or message differs from native.");
        CompareRecords(new ItemStore(world, image).Records, trace.GetProperty("after").GetProperty("allocations"));

        foreach ((int offset, byte[] mutation, string refusal) in new[]
        {
            (0x4E06, new byte[] { 2, 0 }, "insufficient mana"),
            (0x4A34, new byte[] { 1, 0 }, "overlapping timed effect")
        })
        {
            world = RestoreWorld(trace.GetProperty("before"));
            mutation.CopyTo(world.Player.Data, offset);
            byte[] beforeData = world.Player.Data.ToArray();
            var beforeRecords = world.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            var refused = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
            bool threw = false;
            try { _ = refused.CastSpell(11); }
            catch (NotSupportedException) { threw = true; }
            Require(threw && refused.World.Player.Data.AsSpan().SequenceEqual(beforeData) &&
                    beforeRecords.Count == refused.World.Player.Items.Count && beforeRecords.All(pair =>
                        refused.World.Player.Items.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)),
                $"C2 Levitation {refusal} did not refuse before mutation.");
        }
    }

    static void CheckHealMajorSpellCastFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-heal-major-spell-cast-oracle.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == HealMajorSpellCastResultHash &&
                root.GetProperty("traces").GetArrayLength() == 5,
            "C2 Heal Major Wounds spell-cast fixture identity changed.");
        foreach (JsonElement trace in root.GetProperty("traces").EnumerateArray())
        {
            JsonElement setup = trace.GetProperty("setup");
            foreach (string key in new[] { "learningSlice", "castSlice", "effectDispatcherSlice", "effectSlice" })
            {
                JsonElement slice = setup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 native Heal Major Wounds {key} instruction slice changed.");
            }
            Require(trace.GetProperty("nativeReturn").GetInt32() == 1 &&
                    trace.GetProperty("statusCalls")[0][1].GetString() == "You feel healthier!",
                "C2 native Heal Major Wounds cast result changed.");
            RecoveredEpisodeTwoStartWorld world = RestoreWorld(trace.GetProperty("before"));
            var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
            EpisodeTwoSpellView spell = session.Snapshot().Spells.Single(item => item.Index == 27);
            Require(spell.Name == "Heal Major Wounds" && spell.ManaCost == 7 && spell.CanCast,
                "C2 learned Heal Major Wounds is not exposed as castable.");
            EpisodeTwoSpellCastResult result = session.CastSpell(27);
            world = session.World;
            byte[] expectedData = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
            Require(result.Messages.SequenceEqual(new[] { "You feel healthier!" }) &&
                    world.Player.Data.AsSpan(0, 0x5000).SequenceEqual(expectedData.AsSpan(0, 0x5000)),
                $"C2 managed Heal Major Wounds cast differs from native at {trace.GetProperty("name").GetString()}.");
            CompareRecords(new ItemStore(world, image).Records, trace.GetProperty("after").GetProperty("allocations"));
        }
        RequireHealingRefusal(image, root.GetProperty("traces")[0], 27);
    }

    static void CheckIdentifySpellCastFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-identify-spell-cast-oracle.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == IdentifySpellCastResultHash &&
                root.GetProperty("traces").GetArrayLength() == 1,
            "C2 Identify spell-cast fixture identity changed.");
        JsonElement trace = root.GetProperty("traces")[0], setup = trace.GetProperty("setup");
        foreach (string key in new[] { "learningSlice", "castSlice", "effectDispatcherSlice", "identifyEffectSlice", "itemSelectorSlice", "selectorMappingSlice", "itemKnowledgeSlice", "itemNameSlice", "menuRefreshSlice" })
        {
            JsonElement slice = setup.GetProperty(key);
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 native Identify {key} instruction slice changed.");
        }
        Require(trace.GetProperty("nativeReturn").GetInt32() == 0 &&
                trace.GetProperty("statusCalls")[0][1].GetString() == "Enchanted Amulet of Kings",
            "C2 native Identify result changed.");
        RecoveredEpisodeTwoStartWorld world = RestoreWorld(trace.GetProperty("before"));
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        ushort handle = setup.GetProperty("selectedHandle").GetUInt16();
        EpisodeTwoSessionSnapshot state = session.Snapshot();
        EpisodeTwoSpellView spell = state.Spells.Single(item => item.Index == 10);
        ItemView[] targets = state.IdentifyTargets ?? throw new InvalidDataException("C2 Identify targets were not exposed.");
        Require(spell.Name == "Identify" && spell.ManaCost == 3 && spell.CanCast &&
                targets.Select(item => item.Handle).SequenceEqual(new[] { handle }),
            "C2 Identify target selection or castability differs from the captured selector.");
        EpisodeTwoSpellCastResult result = session.CastSpell(10, handle);
        world = session.World;
        byte[] expectedData = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
        Require(result.Messages.SequenceEqual(new[] { "Enchanted Amulet of Kings" }) &&
                world.Player.Data.AsSpan(0, 0x5000).SequenceEqual(expectedData.AsSpan(0, 0x5000)),
            "C2 managed Identify record flags, discovery bits, mana or casting time differ from native.");
        CompareRecords(new ItemStore(world, image).Records, trace.GetProperty("after").GetProperty("allocations"));

        world = RestoreWorld(trace.GetProperty("before"));
        var refused = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        byte[] beforeData = refused.World.Player.Data.ToArray();
        bool refusedMissingTarget = false;
        try { _ = refused.CastSpell(10); }
        catch (ArgumentException) { refusedMissingTarget = true; }
        Require(refusedMissingTarget && refused.World.Player.Data.AsSpan().SequenceEqual(beforeData),
            "C2 Identify without a selected item did not refuse before mutation.");
        bool refusedUncarriedTarget = false;
        try { _ = refused.CastSpell(10, 0x1234); }
        catch (ArgumentException) { refusedUncarriedTarget = true; }
        Require(refusedUncarriedTarget && refused.World.Player.Data.AsSpan().SequenceEqual(beforeData),
            "C2 Identify with an uncarried handle did not refuse before mutation.");
    }

    static void CheckHealingSpellCastFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-healing-spell-cast-oracle.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == HealingSpellCastResultHash &&
                root.GetProperty("traces").GetArrayLength() == 5,
            "C2 Healing spell-cast fixture identity changed.");
        foreach (JsonElement trace in root.GetProperty("traces").EnumerateArray())
        {
            JsonElement setup = trace.GetProperty("setup");
            foreach (string key in new[] { "learningSlice", "castSlice", "effectDispatcherSlice", "effectSlice" })
            {
                JsonElement slice = setup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 native Healing {key} instruction slice changed.");
            }
            Require(trace.GetProperty("nativeReturn").GetInt32() == 1 &&
                    trace.GetProperty("statusCalls")[0][1].GetString() == "You feel healthier!",
                "C2 native Healing cast result changed.");
            RecoveredEpisodeTwoStartWorld world = RestoreWorld(trace.GetProperty("before"));
            var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
            EpisodeTwoSpellView spell = session.Snapshot().Spells.Single(item => item.Index == 30);
            Require(spell.Name == "Healing" && spell.ManaCost == 9 && spell.CanCast,
                "C2 learned Healing is not exposed as castable.");
            EpisodeTwoSpellCastResult result = session.CastSpell(30);
            world = session.World;
            byte[] expectedData = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
            Require(result.Messages.SequenceEqual(new[] { "You feel healthier!" }) &&
                    world.Player.Data.AsSpan(0, 0x5000).SequenceEqual(expectedData.AsSpan(0, 0x5000)),
                $"C2 managed Healing cast differs from native at {trace.GetProperty("name").GetString()}.");
            CompareRecords(new ItemStore(world, image).Records, trace.GetProperty("after").GetProperty("allocations"));
        }

        RecoveredEpisodeTwoStartWorld alteredWorld = RestoreWorld(root.GetProperty("traces")[0].GetProperty("before"));
        alteredWorld.Player.Data[0x55C + 30 * 12] = 8;
        byte[] beforeData = alteredWorld.Player.Data.ToArray();
        var refused = new EpisodeTwoStartSession(image, alteredWorld, importedPartOne: false, showPartOneStory: false);
        bool refusedChangedCost = false;
        try { _ = refused.CastSpell(30); }
        catch (NotSupportedException ex) when (ex.Message.Contains("Healing mana cost", StringComparison.Ordinal)) { refusedChangedCost = true; }
        Require(refusedChangedCost && refused.World.Player.Data.AsSpan().SequenceEqual(beforeData),
            "C2 Healing with an unrecovered mana cost did not refuse before mutation.");
    }

    static void CheckRemoveCurseSpellCastFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-remove-curse-spell-cast-oracle.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == RemoveCurseSpellCastResultHash &&
                root.GetProperty("traces").GetArrayLength() == 1,
            "C2 Remove Curse spell-cast fixture identity changed.");
        JsonElement trace = root.GetProperty("traces")[0], setup = trace.GetProperty("setup");
        foreach (string key in new[] { "learningSlice", "castSlice", "effectDispatcherSlice", "removeCurseEffectSlice", "itemSelectorSlice", "selectorMappingSlice", "menuRefreshSlice" })
        {
            JsonElement slice = setup.GetProperty(key);
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 native Remove Curse {key} instruction slice changed.");
        }
        Require(trace.GetProperty("nativeReturn").GetInt32() == 0 && trace.GetProperty("statusCalls").GetArrayLength() == 0,
            "C2 native Remove Curse result changed.");
        RecoveredEpisodeTwoStartWorld world = RestoreWorld(trace.GetProperty("before"));
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        ushort handle = setup.GetProperty("selectedHandle").GetUInt16();
        EpisodeTwoSessionSnapshot state = session.Snapshot();
        EpisodeTwoSpellView spell = state.Spells.Single(item => item.Index == 17);
        Require(setup.GetProperty("selectorMode").GetInt32() == 0x19 && setup.GetProperty("nativeSelectorOrdinal").GetInt32() == 0 &&
                spell.Name == "Remove Curse" && spell.ManaCost == 4 && spell.CanCast &&
                state.RemoveCurseTargets!.Select(item => item.Handle).SequenceEqual(new[] { handle }),
            "C2 Remove Curse selector or castability differs from the captured native target.");
        EpisodeTwoSpellCastResult result = session.CastSpell(17, handle);
        world = session.World;
        byte[] expectedData = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
        Require(result.Messages.Length == 0 &&
                world.Player.Data.AsSpan(0, 0x5000).SequenceEqual(expectedData.AsSpan(0, 0x5000)),
            "C2 managed Remove Curse flags, mana or casting time differ from native.");
        CompareRecords(new ItemStore(world, image).Records, trace.GetProperty("after").GetProperty("allocations"));

        world = RestoreWorld(trace.GetProperty("before"));
        ushort uncursedHandle = setup.GetProperty("selectedHandle").GetUInt16();
        new ItemStore(world, image).Record(uncursedHandle)[9] = 0x03;
        byte[] beforeData = world.Player.Data.ToArray();
        var refused = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        bool refusedUncursed = false;
        try { _ = refused.CastSpell(17, uncursedHandle); }
        catch (ArgumentException) { refusedUncursed = true; }
        Require(refusedUncursed && refused.World.Player.Data.AsSpan().SequenceEqual(beforeData) &&
                new ItemStore(refused.World, image).Record(uncursedHandle)[9] == 0x03,
            "C2 Remove Curse with an uncursed item did not refuse before mutation.");
    }

    static void CheckHealMediumSpellCastFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-heal-medium-spell-cast-oracle.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == HealMediumSpellCastResultHash &&
                root.GetProperty("traces").GetArrayLength() == 5,
            "C2 Heal Medium Wounds spell-cast fixture identity changed.");
        foreach (JsonElement trace in root.GetProperty("traces").EnumerateArray())
        {
            JsonElement setup = trace.GetProperty("setup");
            foreach (string key in new[] { "learningSlice", "castSlice", "effectDispatcherSlice" })
            {
                JsonElement slice = setup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 native Heal Medium Wounds {key} instruction slice changed.");
            }
            Require(trace.GetProperty("nativeReturn").GetInt32() == 1 &&
                    trace.GetProperty("statusCalls")[0][1].GetString() == "You feel healthier!",
                "C2 native Heal Medium Wounds cast result changed.");
            RecoveredEpisodeTwoStartWorld world = RestoreWorld(trace.GetProperty("before"));
            var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
            EpisodeTwoSpellView spell = session.Snapshot().Spells.Single(item => item.Index == 14);
            Require(spell.Name == "Heal Medium Wounds" && spell.ManaCost == 4 && spell.CanCast,
                "C2 learned Heal Medium Wounds is not exposed as castable.");
            EpisodeTwoSpellCastResult result = session.CastSpell(14);
            world = session.World;
            byte[] expectedData = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
            byte[] data = world.Player.Data;
            Require(result.Messages.SequenceEqual(new[] { "You feel healthier!" }) &&
                    data.AsSpan(0x3D0A, 4).SequenceEqual(expectedData.AsSpan(0x3D0A, 4)) &&
                    data.AsSpan(0x4D5C, 3).SequenceEqual(expectedData.AsSpan(0x4D5C, 3)) &&
                    data.AsSpan(0x4E02, 8).SequenceEqual(expectedData.AsSpan(0x4E02, 8)) &&
                    data.AsSpan(0x4FCA, 4).SequenceEqual(expectedData.AsSpan(0x4FCA, 4)),
                $"C2 managed Heal Medium Wounds cast differs from native at {trace.GetProperty("name").GetString()}.");
            CompareRecords(new ItemStore(world, image).Records, trace.GetProperty("after").GetProperty("allocations"));
        }
        RequireHealingRefusal(image, root.GetProperty("traces")[0], 14);
    }

    static void CheckPhaseDoorSpellCastFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-phase-door-spell-cast-oracle.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == PhaseDoorSpellCastResultHash &&
                root.GetProperty("traces").GetArrayLength() == 384,
            "C2 Phase Door spell-cast fixture identity changed.");

        RecoveredEpisodeTwoStartWorld viewportWorld = RestoreWorld(root.GetProperty("traces")[0].GetProperty("before"));
        ItemStore.Put(viewportWorld.Player.Data, 0x4A64, 1);
        byte[] guardedData = viewportWorld.Player.Data.ToArray();
        var guarded = new EpisodeTwoStartSession(image, viewportWorld, importedPartOne: false, showPartOneStory: false);
        var guardedRecords = new ItemStore(guarded.World, image).Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        bool viewportRefused = false;
        try { _ = guarded.CastSpell(4); }
        catch (NotSupportedException ex) when (ex.Message.Contains("outside recovered map bounds", StringComparison.Ordinal)) { viewportRefused = true; }
        var afterGuardRecords = new ItemStore(guarded.World, image).Records;
        Require(viewportRefused && guarded.World.Player.Data.AsSpan().SequenceEqual(guardedData) &&
                afterGuardRecords.Count == guardedRecords.Count && guardedRecords.All(pair =>
                    afterGuardRecords.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)),
            "C2 Phase Door non-full-map room viewport did not refuse atomically.");
        foreach (JsonElement trace in root.GetProperty("traces").EnumerateArray())
        {
            JsonElement setup = trace.GetProperty("setup");
            foreach (string key in new[] { "learningSlice", "castSlice", "effectDispatcherSlice", "effectSlice", "destinationSlice", "animationSlice", "positionRoutineSlice", "roomViewportSlice", "tileEventSlice" })
            {
                JsonElement slice = setup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 native Phase Door {key} instruction slice changed.");
            }
            int viewportWidth = setup.GetProperty("viewportWidth").GetInt32();
            int viewportHeight = setup.GetProperty("viewportHeight").GetInt32();
            int viewportLeft = setup.GetProperty("viewportLeft").GetInt32();
            int viewportTop = setup.GetProperty("viewportTop").GetInt32();
            Require(trace.GetProperty("nativeReturn").GetInt32() is 0 or 1 && trace.GetProperty("statusCalls").GetArrayLength() == 0 &&
                    (viewportWidth, viewportHeight, viewportLeft, viewportTop) is
                        (25, 25, 0, 0) or (12, 10, 5, 15) or (10, 8, 8, 17),
                "C2 native Phase Door spell-cast result or viewport setup changed.");
            RecoveredEpisodeTwoStartWorld world = RestoreWorld(trace.GetProperty("before"));
            byte[] fixtureBeforeData = world.Player.Data;
            Require(BinaryPrimitives.ReadUInt16LittleEndian(fixtureBeforeData.AsSpan(0x4A64)) == viewportWidth &&
                    BinaryPrimitives.ReadUInt16LittleEndian(fixtureBeforeData.AsSpan(0x4E6E)) == viewportHeight &&
                    BinaryPrimitives.ReadUInt16LittleEndian(fixtureBeforeData.AsSpan(0x3D92)) == viewportLeft &&
                    BinaryPrimitives.ReadUInt16LittleEndian(fixtureBeforeData.AsSpan(0x4CEE)) == viewportTop &&
                    BinaryPrimitives.ReadUInt16LittleEndian(fixtureBeforeData.AsSpan(0x4EE4)) == viewportLeft + viewportWidth &&
                    BinaryPrimitives.ReadUInt16LittleEndian(fixtureBeforeData.AsSpan(0x3D06)) == viewportTop + viewportHeight &&
                    BinaryPrimitives.ReadUInt16LittleEndian(fixtureBeforeData.AsSpan(0x0244)) == 3 &&
                    BinaryPrimitives.ReadUInt16LittleEndian(fixtureBeforeData.AsSpan(0x0242)) == 3,
                "C2 native Phase Door fixture viewport dimensions and bounds disagree.");
            var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
            EpisodeTwoSpellView spell = session.Snapshot().Spells.Single(item => item.Index == 4);
            Require(spell.Name == "Phase Door" && spell.ManaCost == 1 && spell.CanCast,
                "C2 learned Phase Door is not exposed as castable.");
            byte[] expectedData = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
            EpisodeTwoSpellCastResult result = session.CastSpell(4);
            world = session.World;
            byte[] data = world.Player.Data;
            Require(result.Messages.Length == 0 &&
                    data.AsSpan(0x3D0A, 4).SequenceEqual(expectedData.AsSpan(0x3D0A, 4)) &&
                    data.AsSpan(0x4D5C, 3).SequenceEqual(expectedData.AsSpan(0x4D5C, 3)) &&
                    data.AsSpan(0x4E06, 2).SequenceEqual(expectedData.AsSpan(0x4E06, 2)) &&
                    data.AsSpan(0x4E22, 6).SequenceEqual(expectedData.AsSpan(0x4E22, 6)) &&
                    data.AsSpan(0x3D92, 2).SequenceEqual(expectedData.AsSpan(0x3D92, 2)) &&
                    data.AsSpan(0x4EE4, 2).SequenceEqual(expectedData.AsSpan(0x4EE4, 2)) &&
                    data.AsSpan(0x4CEE, 2).SequenceEqual(expectedData.AsSpan(0x4CEE, 2)) &&
                    data.AsSpan(0x3D06, 2).SequenceEqual(expectedData.AsSpan(0x3D06, 2)) &&
                    data.AsSpan(0x4A64, 2).SequenceEqual(expectedData.AsSpan(0x4A64, 2)) &&
                    data.AsSpan(0x4E6E, 2).SequenceEqual(expectedData.AsSpan(0x4E6E, 2)) &&
                    data.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedData.AsSpan(0x0CF2, 0x3000)) &&
                    data.AsSpan(0x4FCA, 4).SequenceEqual(expectedData.AsSpan(0x4FCA, 4)),
                $"C2 managed Phase Door seed{setup.GetProperty("randomSeed").GetUInt32()} position, viewport, map, mana, time, calendar or RNG differs from native: position={data.AsSpan(0x4E22, 6).SequenceEqual(expectedData.AsSpan(0x4E22, 6))}, viewport={data.AsSpan(0x3D92, 2).SequenceEqual(expectedData.AsSpan(0x3D92, 2))}/{data.AsSpan(0x4EE4, 2).SequenceEqual(expectedData.AsSpan(0x4EE4, 2))}/{data.AsSpan(0x4CEE, 2).SequenceEqual(expectedData.AsSpan(0x4CEE, 2))}/{data.AsSpan(0x3D06, 2).SequenceEqual(expectedData.AsSpan(0x3D06, 2))}, actual={Convert.ToHexString(data.AsSpan(0x3D92, 2))}/{Convert.ToHexString(data.AsSpan(0x4EE4, 2))}/{Convert.ToHexString(data.AsSpan(0x4CEE, 2))}/{Convert.ToHexString(data.AsSpan(0x3D06, 2))}, expected={Convert.ToHexString(expectedData.AsSpan(0x3D92, 2))}/{Convert.ToHexString(expectedData.AsSpan(0x4EE4, 2))}/{Convert.ToHexString(expectedData.AsSpan(0x4CEE, 2))}/{Convert.ToHexString(expectedData.AsSpan(0x3D06, 2))}, map={data.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedData.AsSpan(0x0CF2, 0x3000))}, rng={data.AsSpan(0x4FCA, 4).SequenceEqual(expectedData.AsSpan(0x4FCA, 4))}.");
            CompareRecords(new ItemStore(world, image).Records, trace.GetProperty("after").GetProperty("allocations"));
        }
    }

    static void CheckTeleportSpellCastFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-teleport-spell-cast-oracle.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == TeleportSpellCastResultHash &&
                root.GetProperty("traces").GetArrayLength() == 48 &&
                root.GetProperty("roomEventResultSha256").GetString() == TeleportRoomEventResultHash &&
                root.GetProperty("roomEventTraces").GetArrayLength() == 24,
            "C2 Teleport spell-cast fixture identity changed.");

        foreach (JsonElement trace in root.GetProperty("traces").EnumerateArray())
        {
            JsonElement setup = trace.GetProperty("setup");
            Require(setup.GetProperty("spellIndex").GetInt32() == 25 && setup.GetProperty("playerLevel").GetInt32() == 1 &&
                    setup.GetProperty("manaCost").GetInt32() == 4 && setup.GetProperty("castingTime").GetInt32() == 50 &&
                    setup.GetProperty("actorFlags").GetInt32() == 0x0202 && trace.GetProperty("nativeReturn").GetInt32() == 1 &&
                    trace.GetProperty("statusCalls").GetArrayLength() == 0,
                "C2 native Teleport spell setup or result changed.");
            foreach (string key in new[] { "learningSlice", "castSlice", "effectDispatcherSlice", "teleportSlice", "destinationSearchSlice", "openTileSearchSlice", "distanceSlice", "randomSlice", "relocationSlice", "playerPositionSlice", "viewportSlice", "visibilitySlice" })
            {
                JsonElement slice = setup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 native Teleport {key} instruction slice changed.");
            }
            int viewportWidth = setup.GetProperty("viewportWidth").GetInt32();
            int viewportHeight = setup.GetProperty("viewportHeight").GetInt32();
            int viewportLeft = setup.GetProperty("viewportLeft").GetInt32();
            int viewportTop = setup.GetProperty("viewportTop").GetInt32();
            Require((viewportWidth, viewportHeight, viewportLeft, viewportTop) is
                        (25, 25, 0, 0) or (12, 10, 5, 15) or (10, 8, 8, 17),
                "C2 native Teleport viewport setup changed.");
            RecoveredEpisodeTwoStartWorld world = RestoreWorld(trace.GetProperty("before"));
            byte[] beforeData = world.Player.Data;
            Require(beforeData[0x4E0A] == 1 &&
                    BinaryPrimitives.ReadUInt16LittleEndian(beforeData.AsSpan(0x4A64)) == viewportWidth &&
                    BinaryPrimitives.ReadUInt16LittleEndian(beforeData.AsSpan(0x4E6E)) == viewportHeight &&
                    BinaryPrimitives.ReadUInt16LittleEndian(beforeData.AsSpan(0x3D92)) == viewportLeft &&
                    BinaryPrimitives.ReadUInt16LittleEndian(beforeData.AsSpan(0x4CEE)) == viewportTop &&
                    BinaryPrimitives.ReadUInt16LittleEndian(beforeData.AsSpan(0x4EE4)) == viewportLeft + viewportWidth &&
                    BinaryPrimitives.ReadUInt16LittleEndian(beforeData.AsSpan(0x3D06)) == viewportTop + viewportHeight,
                "C2 native Teleport before-state viewport or level disagrees with setup.");
            var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
            EpisodeTwoSpellView spell = session.Snapshot().Spells.Single(item => item.Index == 25);
            Require(spell.Name == "Teleport" && spell.ManaCost == 4 && spell.CanCast,
                "C2 learned Teleport is not exposed as castable.");
            EpisodeTwoSpellCastResult result;
            try { result = session.CastSpell(25); }
            catch (NotSupportedException ex)
            {
                throw new InvalidDataException($"C2 Teleport rejected native trace {trace.GetProperty("name").GetString()}.", ex);
            }
            world = session.World;
            byte[] expectedData = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
            byte[] data = world.Player.Data;
            int destinationCell = 0x0CF2 + (expectedData[0x4E22] * 64 + expectedData[0x4E23]) * 3;
            bool timeMatches = data.AsSpan(0x3D0A, 4).SequenceEqual(expectedData.AsSpan(0x3D0A, 4));
            bool positionMatches = data.AsSpan(0x4E22, 6).SequenceEqual(expectedData.AsSpan(0x4E22, 6));
            bool viewportMatches = data.AsSpan(0x3D92, 2).SequenceEqual(expectedData.AsSpan(0x3D92, 2)) &&
                data.AsSpan(0x4EE4, 2).SequenceEqual(expectedData.AsSpan(0x4EE4, 2)) &&
                data.AsSpan(0x4CEE, 2).SequenceEqual(expectedData.AsSpan(0x4CEE, 2)) &&
                data.AsSpan(0x3D06, 2).SequenceEqual(expectedData.AsSpan(0x3D06, 2)) &&
                data.AsSpan(0x4A64, 2).SequenceEqual(expectedData.AsSpan(0x4A64, 2)) &&
                data.AsSpan(0x4E6E, 2).SequenceEqual(expectedData.AsSpan(0x4E6E, 2));
            bool mapMatches = data.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedData.AsSpan(0x0CF2, 0x3000));
            bool manaMatches = data.AsSpan(0x4E06, 2).SequenceEqual(expectedData.AsSpan(0x4E06, 2));
            bool rngMatches = data.AsSpan(0x4FCA, 4).SequenceEqual(expectedData.AsSpan(0x4FCA, 4));
            bool scheduledStateMatches = data.AsSpan(0x4D5C, 3).SequenceEqual(expectedData.AsSpan(0x4D5C, 3));
            Require((expectedData[destinationCell + 1] & 0x08) == 0 && result.Messages.Length == 0 && timeMatches &&
                    scheduledStateMatches && manaMatches &&
                    positionMatches && viewportMatches && mapMatches && rngMatches,
                $"C2 managed Teleport seed{setup.GetProperty("randomSeed").GetUInt32()} differs: time={timeMatches}, position={positionMatches}, viewport={viewportMatches}, map={mapMatches}, mana={manaMatches}, RNG={rngMatches}, scheduler={scheduledStateMatches}, messages={result.Messages.Length}, actual destination=({data[0x4E23]},{data[0x4E22]}), native=({expectedData[0x4E23]},{expectedData[0x4E22]}), RNG actual/native={Convert.ToHexString(data.AsSpan(0x4FCA, 4))}/{Convert.ToHexString(expectedData.AsSpan(0x4FCA, 4))}.");
            CompareRecords(new ItemStore(world, image).Records, trace.GetProperty("after").GetProperty("allocations"));

        }

        foreach (JsonElement trace in root.GetProperty("roomEventTraces").EnumerateArray())
        {
            JsonElement setup = trace.GetProperty("setup");
            JsonElement slice = setup.GetProperty("roomRevealSlice");
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                "C2 native room-reveal instruction slice changed.");
            RecoveredEpisodeTwoStartWorld world = RestoreWorld(trace.GetProperty("before"));
            var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
            EpisodeTwoSpellCastResult result = session.CastSpell(25);
            world = session.World;
            byte[] data = world.Player.Data;
            byte[] expectedData = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
            int x = expectedData[0x4E23], y = expectedData[0x4E22], cell = 0x0CF2 + (y * 64 + x) * 3;
            Require(result.Messages.Length == 0 && (data[cell + 1] & 0x08) == 0 &&
                    data.AsSpan(0x3D0A, 4).SequenceEqual(expectedData.AsSpan(0x3D0A, 4)) &&
                    data.AsSpan(0x4D5C, 3).SequenceEqual(expectedData.AsSpan(0x4D5C, 3)) &&
                    data.AsSpan(0x4E06, 2).SequenceEqual(expectedData.AsSpan(0x4E06, 2)) &&
                    data.AsSpan(0x4E22, 6).SequenceEqual(expectedData.AsSpan(0x4E22, 6)) &&
                    data.AsSpan(0x3D92, 2).SequenceEqual(expectedData.AsSpan(0x3D92, 2)) &&
                    data.AsSpan(0x4EE4, 2).SequenceEqual(expectedData.AsSpan(0x4EE4, 2)) &&
                    data.AsSpan(0x4CEE, 2).SequenceEqual(expectedData.AsSpan(0x4CEE, 2)) &&
                    data.AsSpan(0x3D06, 2).SequenceEqual(expectedData.AsSpan(0x3D06, 2)) &&
                    data.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedData.AsSpan(0x0CF2, 0x3000)) &&
                    data.AsSpan(0x4FCA, 4).SequenceEqual(expectedData.AsSpan(0x4FCA, 4)),
                $"C2 Teleport room-event trace {trace.GetProperty("name").GetString()} differs from native map or player state.");
            CompareRecords(new ItemStore(world, image).Records, trace.GetProperty("after").GetProperty("allocations"));
        }
    }

    static void RunStatChangePotionTrace(NeImage image, JsonElement trace, string[] messages, int attribute, bool increase)
    {
        JsonElement setup = trace.GetProperty("setup");
        RecoveredEpisodeTwoStartWorld world = RestoreWorld(trace.GetProperty("before"));
        ushort handle = setup.GetProperty("itemHandle").GetUInt16();
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        Require(session.Snapshot().Bag.Any(item => item.Handle == handle && item.Name == "A Potion" && item.CanUse),
            $"C2 stat-change potion subtype {setup.GetProperty("factorySubtype")} is not exposed for use.");
        EpisodeTwoItemUseResult result = session.Use(handle);
        world = session.World;
        byte[] expected = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
        Require(result.Messages.SequenceEqual(messages) && result.State.Bag.All(item => item.Handle != handle) &&
                world.Player.Data.AsSpan(0x3D0A, 4).SequenceEqual(expected.AsSpan(0x3D0A, 4)) &&
                world.Player.Data.AsSpan(0x3D7C, 4).SequenceEqual(expected.AsSpan(0x3D7C, 4)) &&
                world.Player.Data.AsSpan(0x4D5C, 3).SequenceEqual(expected.AsSpan(0x4D5C, 3)) &&
                world.Player.Data.AsSpan(0x4DEE, 20).SequenceEqual(expected.AsSpan(0x4DEE, 20)) &&
                world.Player.Data.AsSpan(0x4E02, 8).SequenceEqual(expected.AsSpan(0x4E02, 8)) &&
                world.Player.Data.AsSpan(0x4E14, 2).SequenceEqual(expected.AsSpan(0x4E14, 2)) &&
                world.Player.Data.AsSpan(0x4E16, 2).SequenceEqual(expected.AsSpan(0x4E16, 2)) &&
                world.Player.Data.AsSpan(0x4E18, 2).SequenceEqual(expected.AsSpan(0x4E18, 2)) &&
                world.Player.Data[0x4FCE] == expected[0x4FCE] &&
                world.Player.Data.AsSpan(0x4E94, 80).SequenceEqual(expected.AsSpan(0x4E94, 80)) &&
                result.State.DeathReason == (expected[0x4FCE] == 4 ? "Killed by a fatally low Constitution" : null) &&
                (attribute != 0 || world.Player.Data.AsSpan(0x4E1E, 2).SequenceEqual(expected.AsSpan(0x4E1E, 2))),
            $"C2 stat-change potion {trace.GetProperty("name").GetString()} differs from native.");
        CompareRecords(new ItemStore(world, image).Records, trace.GetProperty("after").GetProperty("allocations"));

        if (setup.GetProperty("base").GetInt32() == 45)
        {
            RecoveredEpisodeTwoStartWorld unsupportedWorld = RestoreWorld(trace.GetProperty("before"));
            unsupportedWorld.Player.Data[0x4DF6 + attribute] = 1;
            byte[] unsupportedData = unsupportedWorld.Player.Data.ToArray();
            var unsupportedRecords = new ItemStore(unsupportedWorld, image).Records
                .ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            bool refused = false;
            try { _ = new EpisodeTwoStartSession(image, unsupportedWorld, importedPartOne: false, showPartOneStory: false).Use(handle); }
            catch (NotSupportedException ex) when (ex.Message.Contains("no active modifiers", StringComparison.Ordinal)) { refused = true; }
            var unchanged = new ItemStore(unsupportedWorld, image).Records;
            Require(refused && unsupportedWorld.Player.Data.AsSpan().SequenceEqual(unsupportedData) &&
                    unchanged.Count == unsupportedRecords.Count && unsupportedRecords.All(pair =>
                        unchanged.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)),
                "C2 stat-change potion did not refuse an unrecovered modifier state before mutation.");
        }
    }

    static void RequireHealingRefusal(NeImage image, JsonElement trace, int index)
    {
        RecoveredEpisodeTwoStartWorld world = RestoreWorld(trace.GetProperty("before"));
        BinaryPrimitives.WriteInt16LittleEndian(world.Player.Data.AsSpan(0x4E02), -1);
        byte[] beforeData = world.Player.Data.ToArray();
        var beforeRecords = new ItemStore(world, image).Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        Require(!session.Snapshot().Spells.Single(spell => spell.Index == index).CanCast,
            $"C2 healing spell {index} remained castable with invalid health.");
        bool refused = false;
        try { _ = session.CastSpell(index); }
        catch (NotSupportedException) { refused = true; }
        var afterRecords = new ItemStore(session.World, image).Records;
        Require(refused && session.World.Player.Data.AsSpan().SequenceEqual(beforeData) &&
                afterRecords.Count == beforeRecords.Count && beforeRecords.All(pair =>
                    afterRecords.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)),
            $"C2 healing spell {index} with invalid health did not refuse before mutation.");
    }

    static RecoveredEpisodeTwoStartWorld RestoreWorld(JsonElement input)
    {
        byte[] data = Convert.FromHexString(input.GetProperty("dataSegment").GetString()!);
        var records = input.GetProperty("allocations").EnumerateArray().ToDictionary(
            allocation => allocation.GetProperty("handle").GetUInt16(),
            allocation => Convert.FromHexString(allocation.GetProperty("hex").GetString()!));
        var objects = new Dictionary<byte, byte[]>(); var handles = new Dictionary<byte, ushort>();
        for (int index = 1; index < 256; index++)
        {
            ushort objectHandle = ItemStore.Word(data, 0x4A66 + index * 2);
            if (objectHandle == 0) continue;
            handles.Add((byte)index, objectHandle); objects.Add((byte)index, records[objectHandle]); records.Remove(objectHandle);
        }
        ushort playerHandle = ItemStore.Word(data, 0x4EF0);
        return new(new(data, playerHandle, records), checked((short)ItemStore.Word(data, 0x038A)),
            checked((short)ItemStore.Word(data, 0x0388)), new(data[0x4E23], data[0x4E22]), objects, handles);
    }

    static void CompareRecords(IReadOnlyDictionary<ushort, byte[]> actual, JsonElement expected)
    {
        Require(actual.Count == expected.GetArrayLength(), $"C2 item-use heap ownership count differs from native: managed={actual.Count}, native={expected.GetArrayLength()}.");
        foreach (JsonElement item in expected.EnumerateArray())
        {
            ushort handle = item.GetProperty("handle").GetUInt16(); byte[] wanted = Convert.FromHexString(item.GetProperty("hex").GetString()!);
            Require(actual.TryGetValue(handle, out byte[]? raw) && raw.AsSpan().SequenceEqual(wanted),
                $"C2 item-use record {handle:x4} differs from native.");
        }
    }

    static void CheckActorfulShieldFourthUse(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra",
            "episode-2-generated-floor-actorful-shield-scroll-level3-repeat-active-thrice-oracle.json.gz"));
        byte[] fixtureBytes = File.ReadAllBytes(path);
        Require(Convert.ToHexStringLower(SHA256.HashData(fixtureBytes)) == GeneratedFloorActorfulShieldFourthUseFixtureHash,
            "C2 fourth actorful Shield-use fixture bytes changed.");
        using var stream = new MemoryStream(fixtureBytes); using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip);
        JsonElement root = fixture.RootElement, trace = root.GetProperty("trace");
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == GeneratedFloorActorfulShieldFourthUseResultHash &&
                trace.GetProperty("resultSha256").GetString() == "1a743da160f5581c871b9f97d7820770901a45db9ef82fb74c2ef3ffc86422e5" &&
                trace.GetProperty("setup").GetProperty("repeatCount").GetInt32() == 3 &&
                trace.GetProperty("nativeReturn").GetInt32() == 0 &&
                trace.GetProperty("statusCalls").EnumerateArray().Select(call => (call[0].GetInt32(), call[1].GetString()))
                    .SequenceEqual([(0, (string?)"You feel protected!"), (1, "The Gray Wolf missed you!")]),
            "C2 fourth actorful Shield-use native identity changed.");
        byte[] nativeBefore = Convert.FromHexString(trace.GetProperty("before").GetProperty("dataSegment").GetString()!);
        byte[] nativeAfter = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
        JsonElement beforeRecords = trace.GetProperty("before").GetProperty("allocations");
        JsonElement afterRecords = trace.GetProperty("after").GetProperty("allocations");
        JsonElement wolfBefore = beforeRecords.EnumerateArray().Single(row =>
            Convert.FromHexString(row.GetProperty("hex").GetString()!)[1] == 98);
        ushort wolfHandle = wolfBefore.GetProperty("handle").GetUInt16();
        byte[] wolfAfter = Convert.FromHexString(afterRecords.EnumerateArray().Single(row =>
            row.GetProperty("handle").GetUInt16() == wolfHandle).GetProperty("hex").GetString()!);
        int sourceCell = 0x0CF2 + (12 * 64 + 9) * 3;
        Require(nativeBefore[sourceCell + 2] == 0x15 && nativeAfter[sourceCell + 2] == 0 &&
                wolfAfter[23] == 8 && wolfAfter[22] == 11,
            "C2 fourth Shield-use capture no longer records the native Gray Wolf relocation.");

        RecoveredEpisodeTwoStartWorld before = RestoreWorld(trace.GetProperty("before"));
        ushort handle = trace.GetProperty("setup").GetProperty("itemHandle").GetUInt16();
        var session = new EpisodeTwoStartSession(image, before, importedPartOne: false, showPartOneStory: false);
        EpisodeTwoItemUseResult result = session.Use(handle);
        Require(result.Messages.SequenceEqual(["You feel protected!", "The Gray Wolf missed you!"]) &&
                session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(nativeAfter.AsSpan(0, 0x6000)) &&
                result.State.Bag.All(item => item.Handle != handle),
            "C2 fourth actorful Shield use differs from the native messages, gameplay data or item consumption.");
        IReadOnlyDictionary<ushort, byte[]> managedRecords = new ItemStore(session.World, image).Records;
        CompareRecords(managedRecords, afterRecords);
    }

    static void CheckActorfulShieldFourthUse(NeImage image, int level, string fixtureHash, string resultHash)
    {
        string fixtureName = $"episode-2-generated-floor-actorful-shield-scroll-level{level}-repeat-active-thrice-oracle.json.gz";
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra", fixtureName));
        byte[] fixtureBytes = File.ReadAllBytes(path);
        Require(Convert.ToHexStringLower(SHA256.HashData(fixtureBytes)) == fixtureHash,
            $"C2 level-{level} fourth actorful Shield-use fixture bytes changed.");
        using var stream = new MemoryStream(fixtureBytes); using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip);
        JsonElement root = fixture.RootElement, trace = root.GetProperty("trace");
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == resultHash &&
                trace.GetProperty("resultSha256").GetString() == (level == 4
                    ? "8ad9f59ce490ba03fe49356b2d44c4824b1f31f57cdd8943e7375050aa69d30b"
                    : "dda751f6b4f09a85639b8cb4b8945078555f16d166b751d6cf799b708a42b4d0") &&
                trace.GetProperty("setup").GetProperty("repeatCount").GetInt32() == 3 &&
                trace.GetProperty("nativeReturn").GetInt32() == 1 &&
                trace.GetProperty("statusCalls").EnumerateArray().Select(call => (call[0].GetInt32(), call[1].GetString()))
                    .SequenceEqual([(0, (string?)"You feel protected!")]),
            $"C2 level-{level} fourth actorful Shield-use native identity changed.");
        JsonElement nativeAfter = trace.GetProperty("after");
        byte[] afterData = Convert.FromHexString(nativeAfter.GetProperty("dataSegment").GetString()!);
        RecoveredEpisodeTwoStartWorld before = RestoreWorld(trace.GetProperty("before"));
        ushort handle = trace.GetProperty("setup").GetProperty("itemHandle").GetUInt16();
        var session = new EpisodeTwoStartSession(image, before, importedPartOne: false, showPartOneStory: false);
        EpisodeTwoItemUseResult result = session.Use(handle);
        Require(result.Messages.SequenceEqual(["You feel protected!"]) &&
                session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(afterData.AsSpan(0, 0x6000)) &&
                result.State.Bag.All(item => item.Handle != handle),
            $"C2 level-{level} fourth actorful Shield use differs from native messages, gameplay data or consumption.");
        IReadOnlyDictionary<ushort, byte[]> managedRecords = new ItemStore(session.World, image).Records;
        CompareRecords(managedRecords, nativeAfter.GetProperty("allocations"));
    }

    static void CheckActorfulShieldFifthUse(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra",
            "episode-2-generated-floor-actorful-shield-scroll-level3-repeat-active-four-times-oracle.json.gz"));
        byte[] fixtureBytes = File.ReadAllBytes(path);
        Require(Convert.ToHexStringLower(SHA256.HashData(fixtureBytes)) == GeneratedFloorActorfulShieldFifthUseFixtureHash,
            "C2 fifth actorful Shield-use fixture bytes changed.");
        using var stream = new MemoryStream(fixtureBytes); using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip);
        JsonElement root = fixture.RootElement, trace = root.GetProperty("trace");
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == GeneratedFloorActorfulShieldFifthUseResultHash &&
                trace.GetProperty("resultSha256").GetString() == "9183673f80e1bfbb21aedf86405162adcc6068fdb30e1f695067bb34258739d1" &&
                trace.GetProperty("setup").GetProperty("repeatCount").GetInt32() == 4 &&
                trace.GetProperty("nativeReturn").GetInt32() == 0 &&
                trace.GetProperty("statusCalls").EnumerateArray().Select(call => (call[0].GetInt32(), call[1].GetString()))
                    .SequenceEqual([(0, (string?)"You feel protected!"), (1, "The Gray Wolf attacks you 2 times and claws you 1 time!"),
                        (1, "The Gray Wolf bites you!")]),
            "C2 fifth actorful Shield-use native identity changed.");
        JsonElement afterRecords = trace.GetProperty("after").GetProperty("allocations");
        RecoveredEpisodeTwoStartWorld before = RestoreWorld(trace.GetProperty("before"));
        ushort handle = trace.GetProperty("setup").GetProperty("itemHandle").GetUInt16();
        var session = new EpisodeTwoStartSession(image, before, importedPartOne: false, showPartOneStory: false);
        EpisodeTwoItemUseResult result = session.Use(handle);
        byte[] nativeAfter = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
        Require(result.Messages.SequenceEqual(["You feel protected!", "The Gray Wolf attacks you 2 times and claws you 1 time!",
                    "The Gray Wolf bites you!"]) &&
                session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(nativeAfter.AsSpan(0, 0x6000)) &&
                result.State.Bag.All(item => item.Handle != handle),
            "C2 fifth actorful Shield use differs from the native messages, gameplay data or item consumption.");
        IReadOnlyDictionary<ushort, byte[]> managedRecords = new ItemStore(session.World, image).Records;
        CompareRecords(managedRecords, afterRecords);
    }

    static void CheckActorfulShieldFifthUse(NeImage image, int level, string fixtureHash, string resultHash)
    {
        string fixtureName = $"episode-2-generated-floor-actorful-shield-scroll-level{level}-repeat-active-four-times-oracle.json.gz";
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra", fixtureName));
        byte[] fixtureBytes = File.ReadAllBytes(path);
        Require(Convert.ToHexStringLower(SHA256.HashData(fixtureBytes)) == fixtureHash,
            $"C2 level-{level} fifth actorful Shield-use fixture bytes changed.");
        using var stream = new MemoryStream(fixtureBytes); using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip);
        JsonElement root = fixture.RootElement, trace = root.GetProperty("trace");
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == resultHash &&
                trace.GetProperty("resultSha256").GetString() == (level == 4
                    ? "77e153c7a5f1d0dae838b937d5fb88df048cd1c5b36120444da9265639b97d1a"
                    : "ec2ce6ab0343cf8b83a9ea3219ac4d3f5a968f1234dc0afefd38a8606c4de958") &&
                trace.GetProperty("setup").GetProperty("repeatCount").GetInt32() == 4 &&
                trace.GetProperty("nativeReturn").GetInt32() == 1 &&
                trace.GetProperty("statusCalls").EnumerateArray().Select(call => (call[0].GetInt32(), call[1].GetString()))
                    .SequenceEqual([(0, (string?)"You feel protected!")]),
            $"C2 level-{level} fifth actorful Shield-use native identity changed.");
        JsonElement nativeAfter = trace.GetProperty("after");
        byte[] afterData = Convert.FromHexString(nativeAfter.GetProperty("dataSegment").GetString()!);
        RecoveredEpisodeTwoStartWorld before = RestoreWorld(trace.GetProperty("before"));
        ushort handle = trace.GetProperty("setup").GetProperty("itemHandle").GetUInt16();
        var session = new EpisodeTwoStartSession(image, before, importedPartOne: false, showPartOneStory: false);
        EpisodeTwoItemUseResult result = session.Use(handle);
        Require(result.Messages.SequenceEqual(["You feel protected!"]) &&
                session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(afterData.AsSpan(0, 0x6000)) &&
                result.State.Bag.All(item => item.Handle != handle),
            $"C2 level-{level} fifth actorful Shield use differs from native messages, gameplay data or consumption.");
        IReadOnlyDictionary<ushort, byte[]> managedRecords = new ItemStore(session.World, image).Records;
        CompareRecords(managedRecords, nativeAfter.GetProperty("allocations"));
    }

    static void CheckActorfulShieldSixthUse(NeImage image, int level, string fixtureHash, string resultHash, string traceHash)
    {
        string fixtureName = $"episode-2-generated-floor-actorful-shield-scroll-level{level}-repeat-active-five-times-oracle.json.gz";
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra", fixtureName));
        byte[] fixtureBytes = File.ReadAllBytes(path);
        Require(Convert.ToHexStringLower(SHA256.HashData(fixtureBytes)) == fixtureHash,
            $"C2 level-{level} sixth actorful Shield-use fixture bytes changed.");
        using var stream = new MemoryStream(fixtureBytes); using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip);
        JsonElement root = fixture.RootElement, trace = root.GetProperty("trace");
        string[] nativeMessages = level == 3
            ? ["Nothing happens...", "The Gray Wolf attacks you 2 times and claws you 2 times!", "The Gray Wolf bites you!"]
            : ["Nothing happens..."];
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == resultHash &&
                trace.GetProperty("resultSha256").GetString() == traceHash &&
                trace.GetProperty("setup").GetProperty("repeatCount").GetInt32() == 5 &&
                trace.GetProperty("nativeReturn").GetInt32() == (level == 3 ? 0 : 1) &&
                trace.GetProperty("statusCalls").EnumerateArray().Select(call => call[1].GetString()).SequenceEqual(nativeMessages),
            $"C2 level-{level} sixth actorful Shield-use native identity changed.");
        JsonElement nativeAfter = trace.GetProperty("after");
        byte[] afterData = Convert.FromHexString(nativeAfter.GetProperty("dataSegment").GetString()!);
        RecoveredEpisodeTwoStartWorld before = RestoreWorld(trace.GetProperty("before"));
        ushort handle = trace.GetProperty("setup").GetProperty("itemHandle").GetUInt16();
        var session = new EpisodeTwoStartSession(image, before, importedPartOne: false, showPartOneStory: false);
        EpisodeTwoItemUseResult result = session.Use(handle);
        Require(result.Messages.SequenceEqual(nativeMessages) &&
                session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(afterData.AsSpan(0, 0x6000)) &&
                result.State.Bag.All(item => item.Handle != handle),
            $"C2 level-{level} sixth actorful Shield use differs from native messages, gameplay data or consumption.");
        IReadOnlyDictionary<ushort, byte[]> managedRecords = new ItemStore(session.World, image).Records;
        CompareRecords(managedRecords, nativeAfter.GetProperty("allocations"));
    }

    static void CheckGeneratedFloorItemUseFixture(NeImage image, string fixtureName, string fixtureHash,
        string resultHash, ushort level)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra", fixtureName));
        byte[] bytes = File.ReadAllBytes(path);
        Require(Convert.ToHexStringLower(SHA256.HashData(bytes)) == fixtureHash,
            "C2 generated-floor item-use fixture bytes changed.");
        using var stream = new MemoryStream(bytes); using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("resultSha256").GetString() == resultHash,
            "C2 generated-floor item-use fixture identity changed.");
        JsonElement trace = root.GetProperty("trace"), setup = trace.GetProperty("setup");
        bool actorfulItemUseFixture = fixtureName.StartsWith("episode-2-generated-floor-actorful-", StringComparison.Ordinal);
        if (actorfulItemUseFixture)
        {
            bool poisonCureActorful = setup.GetProperty("item").GetString() == "neutralize-poison";
            bool spellBookActorful = setup.GetProperty("item").GetString() == "spell-learning-book";
            Require(setup.GetProperty("actorfulSourceFixtureSha256").GetString() ==
                    (spellBookActorful ? level == 5 ? "5136b9fb68de0dc8e59c34a3f23d41c5ebfc91caae77acf7b728eb8a1a39cca7" : "6c8bd90b4dc0d3cad7a5c58c12eff1941497f0f2fc9188fc49d4a7924b80846a" : poisonCureActorful ? "1ac94b60e90f4d5f9f04a55c645a1642526216e3808113e9155682328630c199" :
                     level == 5 ? "5136b9fb68de0dc8e59c34a3f23d41c5ebfc91caae77acf7b728eb8a1a39cca7" : TimeEffectTrapFixtureHash) &&
                    setup.GetProperty("actorfulSourceTrace").GetString() ==
                        (spellBookActorful ? level == 3 ? "alternateActorfulTraces[0]" : level == 4 ? "alternateActorfulTraces[3]" : "actorfulLevel5Trace" : poisonCureActorful ? level == 3 ? "actorfulTrace:after" : level == 4 ? "actorfulLevel4Trace:after" : "actorfulLevel5Trace:after" :
                         level == 3 ? "alternateActorfulTraces[0]" : level == 4 ? "alternateActorfulTraces[3]" : "actorfulLevel5Trace"),
                "C2 actorful item-use trace is detached from its native generated-floor source.");
        }
        int dimension = 24 + level * 8;
        string itemKind = setup.GetProperty("item").GetString()!;
        int itemKindId = setup.GetProperty("factoryKind").GetInt32();
        int subtype = setup.GetProperty("factorySubtype").GetInt32();
        bool repeatedActive = setup.TryGetProperty("repeatActive", out JsonElement repeatActiveValue) &&
            repeatActiveValue.GetBoolean();
        bool restoreAttributeActiveLoss = setup.TryGetProperty("preparedModifierLoss", out JsonElement preparedLoss) &&
            preparedLoss.ValueKind == JsonValueKind.Object;
        if (restoreAttributeActiveLoss)
        {
            int preparedModifier4 = preparedLoss.TryGetProperty("modifier4", out JsonElement modifier4Value) ? modifier4Value.GetInt32() : 0;
            int preparedModifier2 = preparedLoss.TryGetProperty("modifier2", out JsonElement modifier2Value) ? modifier2Value.GetInt32() : 0;
            Require(preparedLoss.GetProperty("attribute").GetInt32() == subtype - 23 &&
                    (preparedModifier4, preparedModifier2) is (-5, 0) or (0, -5) or (-3, -2) &&
                    preparedLoss.GetProperty("call").GetString() == "1068:1094",
                "C2 actorful Restore Attribute fixture lost its native Modifier4 preparation.");
        }
        string expectedMessage = itemKind switch
        {
            "water" => EpisodeTwoItemUseRules.NoEffectMessage,
            "mana" => "You feel full of mystic power!",
            "neutralize-poison" => EpisodeTwoItemUseRules.NeutralizePoisonMessage,
            "restore-attribute" when restoreAttributeActiveLoss => subtype switch
            {
                23 => "You feel stronger!", 24 => "You feel smarter!", 25 => "You feel hardier!", 26 => "You feel nimbler!",
                _ => throw new InvalidDataException("Unknown generated-floor Restore Attribute potion.")
            },
            "restore-attribute" => "",
            "map-quadrant" or "map-level" => "You feel knowledgable!",
            "spell-learning-book" => trace.GetProperty("statusCalls").GetArrayLength() == 1 ? trace.GetProperty("statusCalls")[0][1].GetString()! : "",
            "object-potion" or "object-scroll" => "You sense objects",
            "trap-potion" or "trap-scroll" => "You sense traps",
            "monsters-potion" or "monsters-scroll" => "You sense monsters",
            "levitation-potion" or "levitation-scroll" => "You float into the air!",
            "shield-scroll" => "You feel protected!",
            "blindness-potion" => "",
            "true-sight-potion" => "",
            "invisibility-potion" => "",
            "speed-potion" => "You feel faster",
            "resist-fire-potion" or "resistance-potion" => EpisodeTwoItemUseRules.ResistancePotionMessage(subtype - 18),
            "attribute-change" => subtype switch
            {
                34 => "You feel weaker!", 35 => "You feel stupider!", 36 => "You feel frailer!", 37 => "You feel clumsier!",
                38 => "You feel stronger!", 39 => "You feel smarter!", 40 => "You feel hardier!", 41 => "You feel nimbler!",
                _ => throw new InvalidDataException("Unknown generated-floor attribute-change potion.")
            },
            _ => "You feel healthier!"
        };
        if (restoreAttributeActiveLoss)
            expectedMessage = subtype switch
            {
                23 => "You feel stronger!", 24 => "You feel smarter!", 25 => "You feel hardier!", 26 => "You feel nimbler!",
                _ => throw new InvalidDataException("Unknown generated-floor Restore Attribute potion.")
            };
        bool healingRecord = (itemKindId, subtype) is (1, 2) or (1, 10) or (1, 16) or (1, 27) or (2, 5) or (2, 31);
        bool manaRecord = itemKindId == 1 && subtype is 12 or 17 or 28;
        bool neutralizePoisonRecord = (itemKindId, subtype) is (1, 11) or (2, 15);
        bool attributeChangeRecord = itemKindId == 1 && subtype is >= 34 and <= 41;
        bool restoreAttributeRecord = itemKindId == 1 && subtype is >= 23 and <= 26;
        bool mapScrollRecord = itemKindId == 2 && (itemKind == "map-quadrant" && subtype == 18 || itemKind == "map-level" && subtype == 38);
        bool spellLearningBookRecord = itemKind == "spell-learning-book" && itemKindId == 2 && subtype == 1;
        bool objectDetectionRecord = itemKind == "object-potion" && (itemKindId, subtype) == (1, 5) ||
            itemKind == "object-scroll" && (itemKindId, subtype) == (2, 7);
        bool trapDetectionRecord = itemKind == "trap-potion" && (itemKindId, subtype) == (1, 8) ||
            itemKind == "trap-scroll" && (itemKindId, subtype) == (2, 9);
        bool monsterDetectionRecord = itemKind == "monsters-potion" && (itemKindId, subtype) == (1, 4) ||
            itemKind == "monsters-scroll" && (itemKindId, subtype) == (2, 8);
        bool levitationRecord = itemKind == "levitation-potion" && (itemKindId, subtype) == (1, 1) ||
            itemKind == "levitation-scroll" && (itemKindId, subtype) == (2, 11);
        bool shieldScrollRecord = itemKind == "shield-scroll" && (itemKindId, subtype) == (2, 4);
        bool blindnessRecord = itemKind == "blindness-potion" && (itemKindId, subtype) == (1, 3);
        bool trueSightRecord = itemKind == "true-sight-potion" && (itemKindId, subtype) == (1, 9);
        bool invisibilityRecord = itemKind == "invisibility-potion" && (itemKindId, subtype) == (1, 13);
        bool speedRecord = itemKind == "speed-potion" && (itemKindId, subtype) == (1, 15);
        bool resistanceRecord = (itemKind is "resist-fire-potion" or "resistance-potion") && itemKindId == 1 && subtype is >= 18 and <= 22;
        int repeatCount = setup.TryGetProperty("repeatCount", out JsonElement repeatCountValue)
            ? repeatCountValue.GetInt32() : repeatedActive ? 1 : 0;
        if (speedRecord && repeatedActive)
        {
            byte[] beforeData = Convert.FromHexString(trace.GetProperty("before").GetProperty("dataSegment").GetString()!);
            byte[] afterData = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
            ushort queueHandle = ItemStore.Word(afterData, 0x4DEC);
            byte[] queue = trace.GetProperty("after").GetProperty("allocations").EnumerateArray()
                .Single(row => row.GetProperty("handle").GetUInt16() == queueHandle)
                .GetProperty("hex").GetString() is string queueHex ? Convert.FromHexString(queueHex) : [];
            bool sourceQueue = repeatCount == 1 && ItemStore.Word(beforeData, 0x4DEC) == 0 ||
                repeatCount == 2 && ItemStore.Word(beforeData, 0x4DEC) != 0 &&
                trace.GetProperty("before").GetProperty("allocations").EnumerateArray().Any(row =>
                    row.GetProperty("handle").GetUInt16() == ItemStore.Word(beforeData, 0x4DEC) &&
                    row.GetProperty("hex").GetString() == "0100010000003c00ceff00000000");
            bool outputQueue = queueHandle != 0 && queue.Length == (repeatCount == 1 ? 14 : 54) &&
                ItemStore.Word(queue, 0) == repeatCount && ItemStore.Word(queue, 2) == (repeatCount == 1 ? 1 : 5) &&
                Enumerable.Range(0, repeatCount).All(index => ItemStore.Word(queue, 4 + index * 10) == 0 &&
                    ItemStore.Word(queue, 6 + index * 10) == 60 && ItemStore.Word(queue, 8 + index * 10) == 0xFFCE &&
                    ItemStore.Word(queue, 10 + index * 10) == 0 && ItemStore.Word(queue, 12 + index * 10) == 0);
            Require(repeatCount is 1 or 2 && ItemStore.Word(beforeData, 0x4E1A) == (repeatCount == 1 ? 150 : 200) &&
                    ItemStore.Word(beforeData, 0x4F1E) == 30 && ItemStore.Word(beforeData, 0x4F20) == 60 &&
                    ItemStore.Word(beforeData, 0x4F22) == 0xFFCE && sourceQueue &&
                    ItemStore.Word(afterData, 0x4E1A) == (repeatCount == 1 ? 200 : 250) && ItemStore.Word(afterData, 0x4F1E) == 30 &&
                    ItemStore.Word(afterData, 0x4F20) == 60 && ItemStore.Word(afterData, 0x4F22) == 0xFFCE &&
                    outputQueue &&
                    ItemStore.Word(afterData, 0x3D0A) - ItemStore.Word(beforeData, 0x3D0A) == 10000 / ItemStore.Word(afterData, 0x4E1A),
                "C2 repeated Speed potion native timer queue, divisor, or scaled action cost changed.");
        }
        if (levitationRecord && repeatedActive)
        {
            byte[] beforeData = Convert.FromHexString(trace.GetProperty("before").GetProperty("dataSegment").GetString()!);
            byte[] afterData = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
            ushort queueHandle = ItemStore.Word(afterData, 0x4DEC);
            byte[] queue = trace.GetProperty("after").GetProperty("allocations").EnumerateArray()
                .Single(row => row.GetProperty("handle").GetUInt16() == queueHandle)
                .GetProperty("hex").GetString() is string queueHex ? Convert.FromHexString(queueHex) : [];
            Require(repeatCount == 1 && ItemStore.Word(beforeData, 0x4F1E) == 30 &&
                    ItemStore.Word(beforeData, 0x4F20) == 62 && ItemStore.Word(beforeData, 0x4F22) == 0xFFFF &&
                    ItemStore.Word(beforeData, 0x4A34) == 1 && ItemStore.Word(beforeData, 0x4DEC) == 0 &&
                    ItemStore.Word(afterData, 0x4F1E) == 29 && ItemStore.Word(afterData, 0x4F20) == 62 &&
                    ItemStore.Word(afterData, 0x4A34) == 2 && queueHandle != 0 && queue.AsSpan().SequenceEqual(
                        Convert.FromHexString("0100010000003e00ffff00000000")) &&
                    ItemStore.Word(afterData, 0x3D0A) - ItemStore.Word(beforeData, 0x3D0A) == 100,
                "C2 repeated actorful Levitation potion native timer, counter, queue or time changed.");
        }
        if (resistanceRecord && repeatedActive)
        {
            byte[] beforeData = Convert.FromHexString(trace.GetProperty("before").GetProperty("dataSegment").GetString()!);
            byte[] afterData = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
            int effectType = 35 + subtype - 18, counterOffset = 0x4A1E + (subtype - 18) * 2;
            ushort queueHandle = ItemStore.Word(afterData, 0x4DEC);
            byte[] queueRecord = trace.GetProperty("after").GetProperty("allocations").EnumerateArray()
                .Single(row => row.GetProperty("handle").GetUInt16() == queueHandle)
                .GetProperty("hex").GetString() is string queueHex ? Convert.FromHexString(queueHex) : [];
            bool firstRepeatState = repeatCount == 1 && ItemStore.Word(beforeData, 0x4F1E) == 30 &&
                ItemStore.Word(beforeData, 0x4F20) == effectType && ItemStore.Word(beforeData, 0x4F22) == 0xFFFF &&
                ItemStore.Word(beforeData, 0x4F24) == 0 && ItemStore.Word(beforeData, 0x4F26) == 0 &&
                ItemStore.Word(beforeData, 0x4DEC) == 0 && ItemStore.Word(beforeData, counterOffset) == 1 &&
                ItemStore.Word(afterData, 0x4F1E) == 29 && ItemStore.Word(afterData, counterOffset) == 2 &&
                queueHandle != 0 && queueRecord.Length == 14 && ItemStore.Word(queueRecord, 0) == 1 &&
                ItemStore.Word(queueRecord, 2) == 1 && ItemStore.Word(queueRecord, 4) == 0 &&
                ItemStore.Word(queueRecord, 6) == effectType && ItemStore.Word(queueRecord, 8) == 0xFFFF;
            bool secondRepeatState = repeatCount == 2 && ItemStore.Word(beforeData, 0x4F1E) == 29 &&
                ItemStore.Word(beforeData, 0x4F20) == effectType && ItemStore.Word(beforeData, 0x4F22) == 0xFFFF &&
                ItemStore.Word(beforeData, 0x4F24) == 0 && ItemStore.Word(beforeData, 0x4F26) == 0 &&
                ItemStore.Word(beforeData, counterOffset) == 2 && ItemStore.Word(afterData, 0x4F1E) == 29 &&
                ItemStore.Word(afterData, 0x4F20) == effectType && ItemStore.Word(afterData, counterOffset) == 3 &&
                queueHandle != 0 && queueRecord.Length == 54 && ItemStore.Word(queueRecord, 0) == 2 &&
                ItemStore.Word(queueRecord, 2) == 5 && ItemStore.Word(queueRecord, 4) == 0 &&
                ItemStore.Word(queueRecord, 6) == effectType && ItemStore.Word(queueRecord, 8) == 0xFFFF &&
                ItemStore.Word(queueRecord, 14) == 1 && ItemStore.Word(queueRecord, 16) == effectType &&
                ItemStore.Word(queueRecord, 18) == 0xFFFF;
            Require(setup.GetProperty("factorySubtype").GetInt32() == subtype &&
                    ItemStore.Word(beforeData, 0x4F20) == effectType && ItemStore.Word(afterData, 0x4F20) == effectType &&
                    (firstRepeatState || secondRepeatState),
                $"C2 stacked resistance subtype{subtype} native queue or counter result changed.");
        }
        JsonElement statusCalls = trace.GetProperty("statusCalls");
        int expectedStatusCount = restoreAttributeActiveLoss
            ? (preparedLoss.TryGetProperty("modifier4", out JsonElement restoreModifier4) && restoreModifier4.GetInt32() < 0 ? 1 : 0) +
              (preparedLoss.TryGetProperty("modifier2", out JsonElement restoreModifier2) && restoreModifier2.GetInt32() < 0 ? 1 : 0)
            : repeatedActive && itemKind == "levitation-potion" || expectedMessage.Length == 0 ? 0 : 1;
        bool expectedStatus = statusCalls.GetArrayLength() == expectedStatusCount &&
            (expectedStatusCount == 0 || statusCalls.EnumerateArray().All(call =>
                call[0].GetInt32() == (itemKind is "object-potion" or "object-scroll" or "trap-potion" or "trap-scroll" or "levitation-scroll" or "shield-scroll" ? 0 : 1) &&
                call[1].GetString() == expectedMessage));
        Require(setup.GetProperty("level").GetInt32() == level &&
                setup.GetProperty("dimensions")[0].GetInt32() == dimension && setup.GetProperty("dimensions")[1].GetInt32() == dimension &&
                trace.GetProperty("nativeReturn").GetInt32() ==
                    (actorfulItemUseFixture && itemKind == "neutralize-poison" && level == 5 ? 0 : 1) && expectedStatus &&
                (itemKind == "water" ? itemKindId == 1 && subtype == 0 : itemKind == "neutralize-poison" ? neutralizePoisonRecord : itemKind == "attribute-change" ? attributeChangeRecord : itemKind == "restore-attribute" ? restoreAttributeRecord : itemKind is "map-quadrant" or "map-level" ? mapScrollRecord : itemKind == "spell-learning-book" ? spellLearningBookRecord : itemKind is "object-potion" or "object-scroll" ? objectDetectionRecord : itemKind is "trap-potion" or "trap-scroll" ? trapDetectionRecord : itemKind is "monsters-potion" or "monsters-scroll" ? monsterDetectionRecord : itemKind is "levitation-potion" or "levitation-scroll" ? levitationRecord : itemKind == "shield-scroll" ? shieldScrollRecord : itemKind == "blindness-potion" ? blindnessRecord : itemKind == "true-sight-potion" ? trueSightRecord : itemKind == "invisibility-potion" ? invisibilityRecord : itemKind == "speed-potion" ? speedRecord : itemKind is "resist-fire-potion" or "resistance-potion" ? resistanceRecord : itemKind == "mana" ? manaRecord &&
                    setup.GetProperty("initialMana").GetInt32() < setup.GetProperty("expectedMana").GetInt32() &&
                    setup.GetProperty("expectedMana").GetInt32() <= setup.GetProperty("maximumMana").GetInt32() : healingRecord &&
                    setup.GetProperty("initialHealth").GetInt32() < setup.GetProperty("expectedHealth").GetInt32() &&
                    setup.GetProperty("expectedHealth").GetInt32() <= 10),
            "C2 native generated-floor consumable result changed.");
        foreach (string key in new[] { "factorySlice", "useSlice", "knowledgeSlice", "calendarSlice" })
        {
            JsonElement slice = setup.GetProperty(key);
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 generated-floor item-use {key} instruction bytes changed.");
        }
        if (mapScrollRecord)
        {
            JsonElement slice = setup.GetProperty("mapRevealSlice");
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                "C2 generated-floor map reveal instruction bytes changed.");
        }
        if (objectDetectionRecord)
        {
            JsonElement slice = setup.GetProperty("objectScanSlice");
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                "C2 generated-floor object scan instruction bytes changed.");
        }
        if (trapDetectionRecord)
        {
            string[] keys = itemKind == "trap-scroll"
                ? ["effectSlice", "dispatchSlice", "trapScanSlice", "distanceSlice", "categorySlice", "knowledgeSlice", "calendarSlice"]
                : ["effectSlice", "trapScanSlice", "distanceSlice", "categorySlice", "knowledgeSlice", "calendarSlice"];
            foreach (string key in keys)
            {
                JsonElement slice = setup.GetProperty(key);
                byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
                int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
                Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                    $"C2 generated-floor trap detection {key} instruction bytes changed.");
            }
        }
        if (monsterDetectionRecord)
        {
            JsonElement slice = setup.GetProperty("effectSlice");
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                "C2 generated-floor Detect Monsters effect instruction bytes changed.");
        }
        if (levitationRecord || shieldScrollRecord || blindnessRecord || trueSightRecord || invisibilityRecord || speedRecord || resistanceRecord)
        {
            JsonElement slice = setup.GetProperty("effectSlice");
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) == slice.GetProperty("sha256").GetString(),
                $"C2 generated-floor {itemKind} effect instruction bytes changed.");
        }

        RecoveredEpisodeTwoStartWorld before = RestoreWorld(trace.GetProperty("before"));
        if (actorfulItemUseFixture)
        {
            ushort actorList = ItemStore.Word(before.Player.Data, 0x4FD2);
            int expectedActors = setup.GetProperty("item").GetString() == "neutralize-poison" ?
                level == 3 ? 6 : level == 4 ? 15 : 3 : level == 3 ? 4 : level == 4 ? 11 : 9;
            Require(actorList != 0 && ItemStore.Word(new ItemStore(before, image).Record(actorList), 0) == expectedActors,
                "C2 actorful item-use source no longer contains its captured scheduled actors.");
        }
        ushort handle = setup.GetProperty("itemHandle").GetUInt16();
        if (actorfulItemUseFixture && itemKind == "map-quadrant")
        {
            var phase = RestoreWorld(trace.GetProperty("before"));
            Convert.FromHexString("02065802000000005402110069100000040000000000")
                .CopyTo(new ItemStore(phase, image).Record(handle), 0);
            var relocation = new EpisodeTwoStartSession(image, phase, importedPartOne: false, showPartOneStory: false);
            var origin = relocation.Snapshot();
            var moved = relocation.Use(handle).State;
            Require((moved.X, moved.Y) != (origin.X, origin.Y) && moved.X >= 0 && moved.X < phase.Width &&
                    moved.Y >= 0 && moved.Y < phase.Height && moved.Clock == origin.Clock + 100 &&
                    moved.Bag.All(item => item.Handle != handle),
                $"C2 Phase Door failed to relocate and consume one scroll on level {level}.");
        }
        var session = new EpisodeTwoStartSession(image, before, importedPartOne: false, showPartOneStory: false);
        Require(session.Snapshot().Bag.Any(item => item.Handle == handle && item.CanUse),
            "C2 generated-floor consumable is not exposed as usable.");
        EpisodeTwoItemUseResult result = session.Use(handle);
        RecoveredEpisodeTwoStartWorld after = session.World;
        byte[] expectedData = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
        int firstDataDifference = -1;
        for (int index = 0; index < 0x6000; index++)
            if (after.Player.Data[index] != expectedData[index]) { firstDataDifference = index; break; }
        Require(result.Messages.SequenceEqual(repeatedActive && itemKind == "levitation-potion" ? [] :
                    itemKind == "restore-attribute" && expectedStatusCount > 1
                        ? Enumerable.Repeat(expectedMessage, expectedStatusCount) : expectedMessage.Length == 0 ? [] : [expectedMessage]) &&
                result.State.Bag.All(item => item.Handle != handle) &&
                firstDataDifference < 0,
            $"C2 managed generated-floor consumable differs from native gameplay state: message={result.Messages.SequenceEqual(expectedMessage.Length == 0 ? [] : [expectedMessage])}, consumed={result.State.Bag.All(item => item.Handle != handle)}, first data difference=0x{firstDataDifference:x4}" +
            (firstDataDifference < 0 ? "." : $" managed=0x{after.Player.Data[firstDataDifference]:x2} native=0x{expectedData[firstDataDifference]:x2}."));
        CompareRecords(new ItemStore(after, image).Records, trace.GetProperty("after").GetProperty("allocations"));
        if (speedRecord)
        {
            JsonElement expiry = trace.GetProperty("speedExpiry");
            RecoveredEpisodeTwoStartWorld expiring = RestoreWorld(trace.GetProperty("after"));
            ItemStore expiryItems = new(expiring, image);
            string[] expiryMessages = PlayerExpiryQueue.AdvanceEpisodeTwo(expiring.Player.Data, expiryItems, 30);
            byte[] expiryData = Convert.FromHexString(expiry.GetProperty("dataSegment").GetString()!);
            Require(expiry.GetProperty("nativeReturn").GetInt32() == 0xD000 &&
                    expiry.GetProperty("currentBefore").GetString() == Convert.ToHexStringLower(expectedData.AsSpan(0x4F1E, 10)) &&
                    expiry.GetProperty("currentAfter").GetString() == Convert.ToHexStringLower(expiryData.AsSpan(0x4F1E, 10)) &&
                    expiry.GetProperty("divisorBefore").GetUInt16() == ItemStore.Word(expectedData, 0x4E1A) && expiry.GetProperty("divisorAfter").GetUInt16() == 100 &&
                    expiry.GetProperty("queueHandleAfter").GetUInt16() == 0 &&
                    expiry.GetProperty("statusCalls").EnumerateArray().Select(call => (call[0].GetInt32(), call[1].GetString()))
                        .SequenceEqual(Enumerable.Repeat((1, (string?)"You feel slower"), repeatCount + 1)) &&
                    expiryMessages.SequenceEqual(Enumerable.Repeat("You feel slower", repeatCount + 1)) &&
                    expiring.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expiryData.AsSpan(0, 0x6000)),
                "C2 Elixir of Speed native expiry differs from divisor, callback, message or gameplay data.");
            CompareRecords(expiryItems.Records, expiry.GetProperty("allocations"));
        }
        if (levitationRecord && repeatedActive)
        {
            JsonElement expiry = trace.GetProperty("levitationExpiry");
            RecoveredEpisodeTwoStartWorld expiring = RestoreWorld(trace.GetProperty("after"));
            ItemStore expiryItems = new(expiring, image);
            string[] expiryMessages = PlayerExpiryQueue.AdvanceEpisodeTwo(expiring.Player.Data, expiryItems, 29);
            byte[] expiryData = Convert.FromHexString(expiry.GetProperty("dataSegment").GetString()!);
            Require(expiry.GetProperty("nativeReturn").GetUInt16() == 0xFFFF &&
                    expiry.GetProperty("currentBefore").GetString() == Convert.ToHexStringLower(expectedData.AsSpan(0x4F1E, 10)) &&
                    expiry.GetProperty("currentAfter").GetString() == Convert.ToHexStringLower(expiryData.AsSpan(0x4F1E, 10)) &&
                    expiry.GetProperty("currentAfter").GetString() == "00003e00ffff00000000" &&
                    expiry.GetProperty("queueHandleBefore").GetUInt16() != 0 &&
                    expiry.GetProperty("queueHandleAfter").GetUInt16() == 0 &&
                    expiry.GetProperty("statusCalls").EnumerateArray().Select(call => (call[0].GetInt32(), call[1].GetString()))
                        .SequenceEqual([(1, (string?)"You float gently to the ground")]) &&
                    expiryMessages.SequenceEqual(["You float gently to the ground"]) &&
                    expiring.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expiryData.AsSpan(0, 0x6000)),
                "C2 repeated Levitation potion native expiry differs from timer, callback, message or gameplay data.");
            CompareRecords(expiryItems.Records, expiry.GetProperty("allocations"));
        }
        if (actorfulItemUseFixture)
        {
            RecoveredEpisodeTwoStartWorld altered = RestoreWorld(trace.GetProperty("before"));
            altered.Player.Data[0x4D5C] ^= 1;
            if (levitationRecord || blindnessRecord || trueSightRecord || invisibilityRecord || resistanceRecord || speedRecord || shieldScrollRecord || monsterDetectionRecord || objectDetectionRecord || trapDetectionRecord || mapScrollRecord || spellLearningBookRecord || healingRecord || manaRecord || neutralizePoisonRecord || attributeChangeRecord || restoreAttributeRecord)
            {
                var shifted = new EpisodeTwoStartSession(image, altered, importedPartOne: false, showPartOneStory: false);
                var read = shifted.Use(handle);
                Require(read.State.Health == result.State.Health && read.State.Clock == result.State.Clock && read.State.Bag.All(item => item.Handle != handle) &&
                        (!(mapScrollRecord || objectDetectionRecord || trapDetectionRecord) || shifted.World.Player.Data.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedData.AsSpan(0x0CF2, 0x3000))) &&
                        shifted.World.Player.Data.AsSpan(0x558, 480).SequenceEqual(expectedData.AsSpan(0x558, 480)),
                    "C2 changing the hour prevented an otherwise valid consumable use.");
                altered = RestoreWorld(trace.GetProperty("before"));
                altered.Player.Data[0x4D5C] = 12;
            }
            byte[] unchangedData = altered.Player.Data.ToArray();
            Dictionary<ushort, byte[]> unchangedRecords = new ItemStore(altered, image).Records
                .ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            bool refused = false;
            var rejected = new EpisodeTwoStartSession(image, altered, importedPartOne: false, showPartOneStory: false);
            try { _ = rejected.Use(handle); }
            catch (NotSupportedException) { refused = true; }
            IReadOnlyDictionary<ushort, byte[]> recordsAfterRefusal = new ItemStore(rejected.World, image).Records;
            Require(refused && rejected.World.Player.Data.AsSpan().SequenceEqual(unchangedData) &&
                    recordsAfterRefusal.Count == unchangedRecords.Count && unchangedRecords.All(pair =>
                        recordsAfterRefusal.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)),
                "C2 invalid generated-floor item use succeeded or mutated state before refusal.");
        }
        if (shieldScrollRecord && repeatedActive)
        {
            var shorter = RestoreWorld(trace.GetProperty("before"));
            ItemStore.Put(shorter.Player.Data, 0x4F1E, 8);
            var sessionWithShorterShield = new EpisodeTwoStartSession(image, shorter, importedPartOne: false, showPartOneStory: false);
            var stacked = sessionWithShorterShield.Use(handle);
            var stackedWorld = sessionWithShorterShield.World;
            Require(stacked.State.Bag.All(item => item.Handle != handle) &&
                    ItemStore.Word(stackedWorld.Player.Data, 0x4E14) == ItemStore.Word(expectedData, 0x4E14) &&
                    PlayerExpiryQueue.CountEpisodeTwoShields(stackedWorld.Player.Data, new ItemStore(stackedWorld, image)) == repeatCount + 1,
                "C2 failed to stack Shield with eight units remaining.");
        }
        if (shieldScrollRecord && !repeatedActive)
        {
            RecoveredEpisodeTwoStartWorld activeShield = RestoreWorld(trace.GetProperty("before"));
            activeShield.Player.Data[0x4F1E] = 1;
            byte[] unchangedData = activeShield.Player.Data.ToArray();
            Dictionary<ushort, byte[]> unchangedRecords = new ItemStore(activeShield, image).Records
                .ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            var unsupportedSession = new EpisodeTwoStartSession(image, activeShield, importedPartOne: false, showPartOneStory: false);
            bool refused = false;
            try { _ = unsupportedSession.Use(handle); }
            catch (NotSupportedException) { refused = true; }
            IReadOnlyDictionary<ushort, byte[]> remainingRecords = new ItemStore(unsupportedSession.World, image).Records;
            Require(refused && activeShield.Player.Data.AsSpan().SequenceEqual(unchangedData) &&
                    remainingRecords.Count == unchangedRecords.Count && unchangedRecords.All(pair =>
                        remainingRecords.TryGetValue(pair.Key, out byte[]? record) && record.AsSpan().SequenceEqual(pair.Value)),
                "C2 generated-floor Shield scroll accepted a timer without an effect or mutated before refusing.");
        }
        if (itemKind == "mana")
        {
            RecoveredEpisodeTwoStartWorld unsupportedMana = RestoreWorld(trace.GetProperty("before"));
            ItemStore.Put(unsupportedMana.Player.Data, 0x4E08, ushort.MaxValue);
            byte[] unchangedManaData = unsupportedMana.Player.Data.ToArray();
            var unsupportedManaItems = new ItemStore(unsupportedMana, image);
            Dictionary<ushort, byte[]> unchangedManaRecords = unsupportedManaItems.Records.ToDictionary(
                pair => pair.Key, pair => pair.Value.ToArray());
            bool refused = false;
            try
            {
                _ = new EpisodeTwoStartSession(image, unsupportedMana, importedPartOne: false, showPartOneStory: false).Use(handle);
            }
            catch (NotSupportedException) { refused = true; }
            var remainingManaRecords = new ItemStore(unsupportedMana, image).Records;
            Require(refused && unsupportedMana.Player.Data.AsSpan().SequenceEqual(unchangedManaData) &&
                    remainingManaRecords.Count == unchangedManaRecords.Count && unchangedManaRecords.All(pair =>
                        remainingManaRecords.TryGetValue(pair.Key, out byte[]? record) && record.AsSpan().SequenceEqual(pair.Value)),
                "C2 generated-floor mana potion accepted negative maximum mana or changed state before refusing.");
        }
        if (resistanceRecord)
        {
            RecoveredEpisodeTwoStartWorld activeResistance = RestoreWorld(trace.GetProperty("before"));
            int offset = 0x4A1E + (subtype - 18) * 2;
            ushort previous = ItemStore.Word(activeResistance.Player.Data, offset);
            ItemStore.Put(activeResistance.Player.Data, offset, (ushort)(previous + 1));
            var protectedSession = new EpisodeTwoStartSession(image, activeResistance, importedPartOne: false, showPartOneStory: false);
            var stacked = protectedSession.Use(handle);
            Require(ItemStore.Word(protectedSession.World.Player.Data, offset) == previous + 2 &&
                    stacked.State.Bag.All(item => item.Handle != handle) && stacked.Messages.SequenceEqual(result.Messages),
                "C2 resistance potion failed to preserve existing protection.");
        }
        if (repeatedActive && itemKind == "blindness-potion")
        {
            JsonElement expiry = trace.GetProperty("blindnessExpiry");
            int expectedExpiryReturn = actorfulItemUseFixture ? level switch
            {
                3 => 0xFD30, 4 => 0xFDF0, 5 => 0xFE90,
                _ => throw new InvalidDataException("Unexpected actorful Blindness floor.")
            } : 0xFEC0;
            Require(expiry.GetProperty("nativeReturn").GetInt32() == expectedExpiryReturn &&
                    expiry.GetProperty("duration").GetUInt16() == 29 &&
                    expiry.GetProperty("currentBefore").GetString() == "1d006600ffff00000000" &&
                    expiry.GetProperty("currentAfter").GetString() == "00006600ffff00000000" &&
                    expiry.GetProperty("queueHandleBefore").GetUInt16() != 0 &&
                    expiry.GetProperty("queueHandleAfter").GetUInt16() == 0 &&
                    expiry.GetProperty("statusCalls").GetArrayLength() == 0,
                "C2 native type-102 stacked expiry trace changed.");
            byte[] expiryData = Convert.FromHexString(expiry.GetProperty("dataSegment").GetString()!);
            ItemStore expiryItems = new(after, image);
            string[] messages = PlayerExpiryQueue.AdvanceEpisodeTwo(after.Player.Data, expiryItems, 29);
            int expiryDifference = -1;
            for (int index = 0; index < 0x6000; index++)
                if (after.Player.Data[index] != expiryData[index]) { expiryDifference = index; break; }
            Require(messages.Length == 0 && expiryDifference < 0 && ItemStore.Word(after.Player.Data, 0x4DEC) == 0 &&
                    Convert.ToHexStringLower(after.Player.Data.AsSpan(0x4F1E, 10)) == expiry.GetProperty("currentAfter").GetString(),
                $"C2 type-102 stacked expiry differs from native at 0x{expiryDifference:x4}.");
            CompareRecords(expiryItems.Records, expiry.GetProperty("allocations"));
        }
        if (repeatedActive)
        {
            RecoveredEpisodeTwoStartWorld unsupported = RestoreWorld(trace.GetProperty("before"));
            ItemStore unsupportedItems = new(unsupported, image);
            ItemStore.Put(unsupported.Player.Data, 0x4F20, 0xffff);
            byte[] unchangedData = unsupported.Player.Data.ToArray();
            var unchangedRecords = unsupportedItems.Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            bool refused = false;
            try { _ = new EpisodeTwoStartSession(image, unsupported, importedPartOne: false, showPartOneStory: false).Use(handle); }
            catch (NotSupportedException) { refused = true; }
            var recordsAfterRefusal = new ItemStore(unsupported, image).Records;
            Require(refused && unsupported.Player.Data.AsSpan().SequenceEqual(unchangedData) &&
                    unchangedRecords.Count == recordsAfterRefusal.Count &&
                    unchangedRecords.All(pair => recordsAfterRefusal.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)),
                $"C2 repeated {itemKind} with invalid effect state did not refuse without mutation.");
        }
        if (trueSightRecord && !repeatedActive)
        {
            JsonElement expiry = trace.GetProperty("trueSightExpiry");
            Require(expiry.GetProperty("nativeReturn").GetInt32() == 1 &&
                    expiry.GetProperty("duration").GetUInt16() == 30 &&
                    expiry.GetProperty("currentBefore").GetString() == "1e004900ffff00000000" &&
                    expiry.GetProperty("currentAfter").GetString() == "00004900ffff00000000" &&
                    expiry.GetProperty("queueHandleBefore").GetUInt16() == 0 &&
                    expiry.GetProperty("queueHandleAfter").GetUInt16() == 0 &&
                    expiry.GetProperty("counterBefore").GetUInt16() == 1 &&
                    expiry.GetProperty("counterAfter").GetUInt16() == 0 &&
                    expiry.GetProperty("resistanceWordBefore").GetUInt16() == expiry.GetProperty("resistanceWordAfter").GetUInt16() &&
                    expiry.GetProperty("statusCalls").GetArrayLength() == 0,
                "C2 native True Sight expiry trace changed.");
            byte[] expiryData = Convert.FromHexString(expiry.GetProperty("dataSegment").GetString()!);
            string[] messages = PlayerExpiryQueue.AdvanceEpisodeTwo(after.Player.Data, new ItemStore(after, image),
                expiry.GetProperty("duration").GetUInt16());
            int expiryDifference = -1;
            for (int index = 0; index < 0x6000; index++)
                if (after.Player.Data[index] != expiryData[index]) { expiryDifference = index; break; }
            Require(messages.Length == 0 && expiryDifference < 0 &&
                    Convert.ToHexStringLower(after.Player.Data.AsSpan(0x4F1E, 10)) == expiry.GetProperty("currentAfter").GetString() &&
                    ItemStore.Word(after.Player.Data, 0x4A46) == expiry.GetProperty("counterAfter").GetUInt16() &&
                    ItemStore.Word(after.Player.Data, 0x4940) == expiry.GetProperty("resistanceWordAfter").GetUInt16(),
                $"C2 True Sight expiry differs from native: messages={messages.Length}, first data difference=0x{expiryDifference:x4}.");
            CompareRecords(new ItemStore(after, image).Records, expiry.GetProperty("allocations"));
        }
        if (invisibilityRecord && !repeatedActive)
        {
            JsonElement expiry = trace.GetProperty("invisibilityExpiry");
            Require(expiry.GetProperty("nativeReturn").GetInt32() == 0xFFFF && expiry.GetProperty("duration").GetUInt16() == 30 &&
                    expiry.GetProperty("currentBefore").GetString() == "1e004700ffff00000000" &&
                    expiry.GetProperty("currentAfter").GetString() == "00004700ffff00000000" &&
                    expiry.GetProperty("queueHandleBefore").GetUInt16() == 0 && expiry.GetProperty("queueHandleAfter").GetUInt16() == 0 &&
                    expiry.GetProperty("counterBefore").GetUInt16() == 1 && expiry.GetProperty("counterAfter").GetUInt16() == 0 &&
                    expiry.GetProperty("statusWordBefore").GetUInt16() == expiry.GetProperty("statusWordAfter").GetUInt16() &&
                    expiry.GetProperty("statusCalls").GetArrayLength() == 0,
                "C2 native Invisibility expiry trace changed.");
            byte[] expiryData = Convert.FromHexString(expiry.GetProperty("dataSegment").GetString()!);
            string[] messages = PlayerExpiryQueue.AdvanceEpisodeTwo(after.Player.Data, new ItemStore(after, image),
                expiry.GetProperty("duration").GetUInt16());
            int expiryDifference = -1;
            for (int index = 0; index < 0x6000; index++)
                if (after.Player.Data[index] != expiryData[index]) { expiryDifference = index; break; }
            Require(messages.Length == 0 && expiryDifference < 0 &&
                    Convert.ToHexStringLower(after.Player.Data.AsSpan(0x4F1E, 10)) == expiry.GetProperty("currentAfter").GetString() &&
                    ItemStore.Word(after.Player.Data, 0x4A42) == expiry.GetProperty("counterAfter").GetUInt16() &&
                    ItemStore.Word(after.Player.Data, 0x493C) == expiry.GetProperty("statusWordAfter").GetUInt16(),
                $"C2 Invisibility expiry differs from native: messages={messages.Length}, first data difference=0x{expiryDifference:x4}.");
            CompareRecords(new ItemStore(after, image).Records, expiry.GetProperty("allocations"));
        }
    }

    static void CheckDetectMonstersStackFixture(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-detect-monsters-stack-oracle.json.gz"));
        byte[] bytes = File.ReadAllBytes(path);
        Require(Convert.ToHexStringLower(SHA256.HashData(bytes)) == "966b71e116b27d4c0de5e7c03552e179bc690d91b4a20f28c3c512e18b986aba",
            "C2 Detect Monsters stack fixture bytes changed.");
        using var stream = new MemoryStream(bytes); using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        Require(root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("parentFixtureSha256").GetString() == "5fdc7a9113477205abe50c1f89c9f469568f5a6aa03cd48c2b297fc281c94fbc" &&
                root.GetProperty("parentResultSha256").GetString() == ResultHash &&
                root.GetProperty("resultSha256").GetString() == "790b7769c95958ced2bfeb6094df7bbbffcdde6ef308889a8fcac126239fa95f",
            "C2 Detect Monsters stack fixture lineage changed.");
        JsonElement trace = root.GetProperty("trace"), setup = trace.GetProperty("setup");
        Require(setup.GetProperty("firstUseWasNative").GetBoolean() && setup.GetProperty("secondHandleAllocatedByNativeFactory").GetBoolean() &&
                setup.GetProperty("secondRecordCopiedFromFirstFactoryOutput").GetBoolean() && setup.GetProperty("activeBagSlotArrangedBetweenUses").GetBoolean(),
            "C2 Detect Monsters stack fixture setup changed.");
        foreach (string key in new[] { "useSlice", "factorySlice" })
        {
            JsonElement slice = setup.GetProperty(key);
            byte[] nativeCode = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            Require(Convert.ToHexStringLower(SHA256.HashData(nativeCode.AsSpan(slice.GetProperty("offset").GetInt32(), slice.GetProperty("length").GetInt32()))) ==
                    slice.GetProperty("sha256").GetString(), $"C2 Detect Monsters stack {key} instruction bytes changed.");
        }
        Require(trace.GetProperty("nativeReturn").GetInt32() == 1 &&
                trace.GetProperty("statusCalls").GetArrayLength() == 0,
            "C2 native Detect Monsters stack result changed.");
        JsonElement before = trace.GetProperty("before"), after = trace.GetProperty("after");
        byte[] beforeData = Convert.FromHexString(before.GetProperty("dataSegment").GetString()!);
        byte[] expectedData = Convert.FromHexString(after.GetProperty("dataSegment").GetString()!);
        ushort handle = setup.GetProperty("itemHandle").GetUInt16();
        Require(ItemStore.Word(beforeData, 0x4A48) == 1 && (beforeData[0x3D7C] & 0x10) != 0 &&
                ItemStore.Word(beforeData, 0x4F1E) == 30 && ItemStore.Word(beforeData, 0x4F20) == 93 &&
                ItemStore.Word(beforeData, 0x4DEC) == 0 && ItemStore.Word(expectedData, 0x4A48) == 2 &&
                ItemStore.Word(expectedData, 0x4F1E) == 29 && ItemStore.Word(expectedData, 0x4DEC) != 0 &&
                ItemStore.Word(expectedData, 0x4DEC) != handle,
            "C2 native Detect Monsters stack state changed.");
        RecoveredEpisodeTwoStartWorld world = RestoreWorld(before);
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        EpisodeTwoItemUseResult result = session.Use(handle);
        world = session.World;
        Require(result.Messages.Length == 0 && result.State.Bag.All(item => item.Handle != handle) &&
                world.Player.Data.AsSpan(0, 0x5000).SequenceEqual(expectedData.AsSpan(0, 0x5000)) &&
                world.Player.Data.AsSpan(0x4D5C, 5).SequenceEqual(expectedData.AsSpan(0x4D5C, 5)) &&
                world.Player.Data.AsSpan(0x4FCA, 4).SequenceEqual(expectedData.AsSpan(0x4FCA, 4)),
            "C2 Detect Monsters potion stacking differs from native counter, timer, queue, clock, messages or data.");
        CompareRecords(new ItemStore(world, image).Records, after.GetProperty("allocations"));

        RecoveredEpisodeTwoStartWorld unsupported = RestoreWorld(before);
        unsupported.Player.Data[0x4F1E] = 29;
        byte[] unchangedData = unsupported.Player.Data.ToArray();
        var unchangedRecords = new ItemStore(unsupported, image).Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        bool refused = false;
        try { _ = new EpisodeTwoStartSession(image, unsupported, importedPartOne: false, showPartOneStory: false).Use(handle); }
        catch (NotSupportedException ex) when (ex.Message.Contains("existing detection effect is not recovered", StringComparison.Ordinal)) { refused = true; }
        var recordsAfterRefusal = new ItemStore(unsupported, image).Records;
        Require(refused && unsupported.Player.Data.AsSpan().SequenceEqual(unchangedData) &&
                unchangedRecords.Count == recordsAfterRefusal.Count &&
                unchangedRecords.All(pair => recordsAfterRefusal.TryGetValue(pair.Key, out byte[]? raw) && raw.AsSpan().SequenceEqual(pair.Value)),
            "C2 Detect Monsters stacking outside the captured timer state did not refuse without mutation.");
    }

    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidDataException(message);
    }
}

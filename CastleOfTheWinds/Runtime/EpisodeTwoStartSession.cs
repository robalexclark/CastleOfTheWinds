using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

public sealed record EpisodeTwoObjectSnapshot(byte Index, byte[] State);
public sealed record EpisodeTwoSpellView(int Index, string Name, int ManaCost, bool CanCast);
public sealed record EpisodeTwoLevelUpChoiceView(int Index, string Name);
public sealed record EpisodeTwoStoryView(ushort Page, string Text, bool HasNext, string? Title = null);
public sealed record EpisodeTwoSessionSnapshot(ushort Level, short X, short Y, short Health, short MaximumHealth,
    short Mana, short MaximumMana, uint Clock, byte[] Attributes, short Width, short Height, ushort PlayerHandle,
    byte[] Map, EpisodeTwoObjectSnapshot[] Objects, ItemView[] Bag, ItemView[] Ground,
    EpisodeTwoSpellView[] Spells, EpisodeTwoStoryView? Story = null, string? DeathReason = null,
    ItemView[]? IdentifyTargets = null, ItemView[]? RemoveCurseTargets = null, string? Targeting = null,
    ItemView? FreeHand = null, GearView[]? Equipment = null,
    EpisodeTwoLevelUpChoiceView[]? LevelUpChoices = null);
public sealed record EpisodeTwoMoveResult(bool Moved, EpisodeTwoSessionSnapshot State, string? Message = null);
public sealed record EpisodeTwoPickupResult(EpisodeTwoSessionSnapshot State, string[] Messages);
public sealed record EpisodeTwoItemUseResult(EpisodeTwoSessionSnapshot State, string[] Messages,
    EpisodeTwoRingAnimationView? Animation = null)
{
    public string Message => string.Join("\n", Messages);
}
public sealed record EpisodeTwoRingAnimationView(short X, short Y, int[][] Frames, int FrameCentiseconds);
public sealed record EpisodeTwoSpellCastResult(EpisodeTwoSessionSnapshot State, string[] Messages)
{
    public string Message => string.Join("\n", Messages);
}
public sealed record EpisodeTwoLevelUpResult(EpisodeTwoSessionSnapshot State, string[] Messages);

public sealed class EpisodeTwoStartSession
{
    static readonly string[] CapturedLevelElevenSecretRouteInputs =
    [
        "0ca199d860753016d4e434853783099c2911fb4d1a5a76b15f4dcca1a99d6711:d47dcf1d4708db9a63a34178b3b1afd5a906c5349998fd670e4ececa9e9e4e57",
        "abb1cc26be7dda8a24db1e9e9892a7a70693b59b1b9d4fedae0aec745019ea7f:7aeb88013335c19418ef6f9cd17b2745ec63ab888cf4994e072a903e8a2cab5f",
        "1ad3c433ac97cea75164eed7dc37d697c1b23193bc99f880a8fb550d0b598fc3:33ca4bc4ec2289c985fc840ec24434f4b9c6082779ff6462a30ec4a0cc6b0694",
        "1b45d7e5a83ee019ae9ae9b9dcbbacaa757b4548c66b626787c9b6c466a5b8f2:e05f8ccce57541168a50620f2ffa963f04ee6105828e4307d1a94c8229a822cb"
    ];
    static readonly string[] CapturedLevelTwelveRouteStates =
    [
        "139d6aa086ccf327850847fdb0be6535760ad82585abe8a0d10276cd237d86a3:28032a4423c06eb79bb8ab85e62687d6c55affcebc731d57c6e0eab33e5b03d3",
        "02129bd31ae752a757869f384741d1dfacacf51a826797299fb244d7b1710625:191ca88d462f1a9e97feb2ebbf0b76b1fcc2c0f71880972314b9532257e6286c",
        "16f9991a42b1632257b4af9b4c39d31292ac844dc7bc2f3840a9e0a4368c9044:11768cb96bc5adf0a30d98072a4f924119ad1afb483799225a44954e3ce27f71",
        "2ad23972a1a5691500faf971ec9b9ad56fbb43b7b7c728956b6f5dddbfc5c71e:7ee6b0f6e3226ad11fc72836c4e7ef8c2f308c9839e7a8bfb6aabc0f55e9f1c6",
        "8151f15d82247c7199a6d9a75a9991240f901258fc9788a08d198a0bb79b9c23:af105b890138e0f82a0d233b66d82aa8c964e8d2708a6e0a4f55f0669f1f8c79",
        "711c675807243d6cf95eac6db9e82994854bdf08d7905aa4ef05e8830ff03c1f:5befc8906cf2f6ff0eb3d3560355f732b45d8456cdf3e3c17ba797e82ea4bade",
        "16f81a7d70e424c762019eb9805ff202f2f0112cb35943b5870cf31132181626:99e71b1bdcbd65f6cf5097ae8dc0c5eec911dd1872db0aea7c212c9be95e1eff",
        "494fe01d1c96287d45fcd6e01037bce3c04158ebbf1014c81624f2d06f546dad:f1a1776309987e697eb266f63f79ee071f3b29fc8832be3e7c8c7b8ccb624351",
        "362ec4707b193cb142484b2ce26cf71ff581d8fdd5b2650ced15c4a5dafb40d8:a2b7f8c54e2f89236c03426913c0b7dc88c2db8801bc03ab068510437aa2c2d9",
        "5b385f90cc8dbc93fa9f83b4300d6d15ad1aca585f50af6aee3c22c9e7e0e593:4c0950f0cd07eb8c83daa5611546f6c9066733a2dfe8066327a0278ca1289dbf",
        "938118252247b06218ceaf25c67be1c7d2f437056b58ec2c8f5971ee4ffb278f:95dc5d1e4c4a0a6fa2511670b53afd413bc3b2c2b70bbc36d6aae805c99e3e52",
        "3cceeba5bfe7c7e62f1b5fcb38c604a268a69f74b9101e32ca1547ee0621049c:fb20adf211295306a046975d1fe68eade358e73c0a0e5cffadd6763e655a3e98",
        "8d2d0129b9969bb7c041b392cb0dbaf37b3d14609286992efd9ede4f273db56d:3e5dfc4e76668d0108df203b852c70c4497324fe473515efd7a6b024252833ef",
        "1f996005880b971bc19acf6a2964e57809e4df13d8441d8d5507cedac5b23e13:02355d066b00372ae959e67f6ad4b250a8faea210703519c702b9c3dded556c1",
        "0c2dfcf135abbf73230d5e0b2f0bc964b68fb4654063ae4873e620bf6e0ef9b2:4c1340bd1fbbca184b9b752c88201aa779ba6886dd4a1f3d778112d9c2244ea8",
        "ef1bb2f050cff070eb9ee1a2db800d9656742113917a1d2c920bd3e57388337f:54daf643556791cc1d2ef8caf79c6cfd4280784e5498a18425e842a18e851c5b",
        "db502c3e604d234681d9613c3d7c357cca4f854ab57c4dd70daa8786acdd3fc1:a66e752f15c621974a8036003986531cbe9b9f10138dc966d673d1dcad99b84f",
        "f44c914190ef0297e1140b0cfe1e4d319650306530b5b967d71c5770c9867bf8:df7ce0bb62f0f29fdef36b76c24162268b51591dde3bc8a1458ff9227e1df040",
        "b69c9c69e18b4bdc2e1d5dec27e7774eb0c1a138010567467c3ec257c70e1492:282b270db62a07ab58c9db6d9d6e9111f02cf4313e2599ab72e7eb2659bac486",
        "0ea08e02edff4f5c2937813cfaba0c4a66e764a751e892fd048b34acea0dbc3a:929bc2c5c1300f818bc2b887129f394f581939a01e844514bdf71b78a1d0720b",
        "41b4673032ead023f80b29962a572860b848848ed1bab35a44d415103159d70f:dee25f0a23d56fdcc2aa8349990ff400fa96c5ad2b44ed76fe78b61d6556b8e9",
        "24428d3a97f4c79431b52174ae0a12ed46a6920b024c091c27216195597c43e9:acda7d8befe035dcc27fd576774194fabd51de4a5496e7a8557ba412951b86ac",
        "83eaa5181434be9f0ac455594ca50a9e7a7d0a00e7ae133299d6b0ebfc4b8a8f:c76019951a614efe8179dacf5b88e8e5a6c4563815968528df931551c82c56b1",
        "b6835ca287399113a773b372e2873fbce6deaea6bd78850ec32ac204107e68d3:11d29eaf3ea22082f3b820caebddfa1156c8b4d1065938373e13dfe7b63255c8",
        "5400329638ba789cc6538a4f799e53071586ce8f37f61b8dca8176bf8eb848e0:e44564ff6ae9fa44b9af46f51c2f3509146e313ef96d91a57c3c9b99b0306a0c",
        "4602047b68d57777ef4f893b2924a570f11c1ad9c38b4a6d3ad1a24238974ec9:aea0dd914ecb03b36ed813cdf000269af2070c9634db542448043e35b74bdf7c",
        "42c6b8579188beb0796d912def0a6a5871f5cd7519e8559ba3d499c7ea1464c8:5abeeb6d0160afa9897573a491a9c11fdf961873b9b00d6558eb7acf96066a49",
        "54a09008a20122054661b8564fa39a75ae69ad0b1a8ab67dce4ed379b47dbbd6:dc21c3e318d689d86ea4fb06e533f1f0ad45e7ffadedb9b8ee31d4491e51ff52",
        "fb54cfb3a2046c29e236abe7db9db38374df1f98c8f7b7e3746621a414cd1265:0d47de563684ed81c96e918a26f6afb209b370e31f11db944080f6c5abf3fc20",
        "8cf7567be5731047de42119d621334d0237cc7e42c9892eaba5ebab46ac1dc8f:f70e76ac48266a75810b50471ba04b35d6305ebe42c771b174eb94721f9e5f2a",
        "e01c23062030eea106499e91aaf6d960bf6ccb73dbb3161b7aad72764632f51e:789c92e4109833246a4172c47215c34755b6fbcec93cf59a1493b94d2a4b218f",
        "afe849df66d4db8668fe412e0404b8a08296e9fc81f993c8bea75b75e6ed51a3:1068815f68bd0581c65f4de390cded9d07fb63dfb5d1a815e242b85233d80b86",
        "fbb50404c713dfd4e0b839c138b8ffaf6d2e63261747d803a50a46387f5e2909:05ce7811fdfa258df77347087e02067d1d82b8cc5014d07e94c88829749c0689",
        "49dcdc139fc758c8772bd23b9ab09e5d05f16f3847c098b2581384a21194aa71:3c3fe9596d8d01fb1d1093b1ac01fdf6767776be215193018eb6ae56d45eb455",
        "bc15ec7f5d7f33454f677036eaa94d12aa109e1fb42949616492f2d85faf9052:6223c6941552e32bcb33a99cfc8ab721b2f6c98c0bf670eccf74c527a8795648",
        "bbf77f2144d8767cc98ff23644676c9eb78b5fb03d06f21a9270cfe18acdf089:17a76608c558cceb9d5e467390839c9bcc90d82fd5257925040eaeb84cac5b53",
        "8db3fa295d9eb2c3f47d56146aafb9feb9301496df441d5a2a9acac012d600ed:b16fb0440b99abff9e893c9ad7d995483804da84aa7eb9770be72151b36ac3e7",
        "733b380f69b4654652fe931661c55b9ba49359b9bcfeecdf2b975ae8ebbc7b0d:2f4f1a4aa366d0b2d510a186bf2ad146e2add4eedaddefbd6a7905847605a471",
        "44ea0da13d519d56508f786f1fe078ce57ee19a739faf3cff85da2ace4414c03:4cad0db2b9d77f05f0535b542438a72929b41d7fb50462835814783a1001a3a3",
        "4431b12467ac6fc22a305e5e98743cb9f09f873d0175b24e388dcdeeff4cb898:d09589f24bf1fab46c4f7e9246e4ed8787109937ba8a6bf9a8e993dde864ec6f"
    ];
    static readonly ushort[] CapturedLevelTwelveRouteActions = [4, 5, 6, 6, 5, 5, 5, 5, 5, 5, 5, 4, 6, 5, 5, 5, 5, 5, 5, 5, 5, 4, 6, 6, 7, 7, 8, 8, 8, 8, 1, 1, 1, 1, 1, 1, 1, 1, 1];
    static readonly string[] CapturedLevelThirteenSecondMoveInputs =
    [
        "f8c8fcadb5ac5874076a99cc1591ee6d7f2a497e4135bbeb9a9d79bb41aa5411:7dbab991de30d39c4dcff8b532ccb62725774feeb87961eb312c14962792fab7",
        "3310c411ee093c8c68b00c9541e3fedabdad840106b653d84726d01fdc94f1e2:7dbab991de30d39c4dcff8b532ccb62725774feeb87961eb312c14962792fab7",
        "203f8e9a875dbdc39dc5e15cc12a59dc0d2a7a5a652629508c4aa88f2b046a00:7dbab991de30d39c4dcff8b532ccb62725774feeb87961eb312c14962792fab7",
        "e76671719fde964bc8678f11cc07339bcc6b783ad1c39dfe8436014d6dfc5950:7dbab991de30d39c4dcff8b532ccb62725774feeb87961eb312c14962792fab7",
        "123630c38b97adb6b967c4a42bd478cd5c8cac66d511c4324f72b29c2b7b8978:7dbab991de30d39c4dcff8b532ccb62725774feeb87961eb312c14962792fab7",
        "49e9ac5967232460a42e930ea0cc25690119c4067e3eb4571d8e7498400c2f70:7dbab991de30d39c4dcff8b532ccb62725774feeb87961eb312c14962792fab7",
        "bf309b4fc7127a81ddd43992c22b33b8ae50e8ef3fc07b51a302bf1a7f42b9bb:7dbab991de30d39c4dcff8b532ccb62725774feeb87961eb312c14962792fab7",
        "cfc253d766d9c4be61c35e04643b309e245fe38ab2eb29891682ef1a878003c2:7dbab991de30d39c4dcff8b532ccb62725774feeb87961eb312c14962792fab7"
    ];
    static readonly string[] CapturedLevelThirteenThirdMoveInputs =
    [
        "203cf2a0e8ceeea727905222f5e5978c904c34d30d8956d6b72274a80d3b3622:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "f4dbb2468ca3ed2879e2cffa65645f51256cbb752b657191520d63f1bb2fe645:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "119c3ddf3dcae2b7b96d7fcff80c622082e58009c6a88c1dc7c9ae1cf7650f5e:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "6941de258530bc3804306445822be9812ffbdf108d898c4f6ace1223cf81a4b0:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "6f3d9194e51774c4fb86c77d7b2dd3cc36940dc3fa71c443892b3fa78b9e06ef:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "1c4c175b0c69a8624b2c3518ea6e8e8fc6801dca198d7317cc38ad61aa5d6e1d:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "5ff526f59c31bdbe069a8994dcbe318ee5a4fa3b80f57efdd3ea94a88aeaf616:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "a63def0f2f3006ab193d71b068496d1d237919361156a1242bece2c7cd0f9a55:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "b1f40abdc684f06da9c806ab0570b65e8489b0765fd40fc42e74cd1029c1e39e:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "51691732a17fc4b5243d17642b474a62eb4cca811797e4e9acb4149ddf444095:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "01522d2a5095804fffc42bc68993c58e4595b65c34206810deeec7b9600de781:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "764a53b571a98b67e062f6ad070976f23be7f05872a0cd6fccabc5646ff4a924:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "6f1563b89b54408e6089316b37b44cde50121840650b0e799196d7ff58b6ee30:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "eabf2114f9a538f6f810e9243a6ff7ae6e50b4a54f1bdd71dca9cd70b1ffd0a1:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "88439f550cbdbb84d5bc699b32f8d42f0c00d8dfe3288a6684ee25a1cb4b1f01:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "0eda908c5fe31ca77655b6a2d192648a3e176cfad76bcf8a7f7fd350f2410140:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "c2c5dcf50c2ca39c012bd95383db0a7e998b780ec4a30c010b19c4eb3cff8910:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "3d13a44dab230adffa0fd1426b62d90a0e9bbef214f4d8afdff3560e70e3e45d:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "fb69649514ef95d4ae0f5372c86e5c07c3b3e6dc28e47df96a053522918393cd:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "ee06d035c9a36c50d0795fc1684c4f0149d5389f940af66f75e9ebf0ee87bcaf:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "8cf882c025a93d5e74d41bb024723292b00e1afd47a154a4a6ad834ccd383dc1:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "a4b8ab4e91c40a24ffb35f11f9560a3563f2bb4e73b445cded4a9e44ba6910c8:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "c1c7628d0d8cca2de1be7c79f26079234644c9a11a96d3ee4c01294ed6f8f090:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "5cabb261415f6e046d7214135a63502278dc0d92c173d7e19f9f4356a08495b1:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "64ee92b3c661edbe14e36eafee77ea70749fc6eb2e1379a59e93db615104fb91:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "194b32478cddda057d9145da528f0ed89608ac7f8d40cbbe87df285780d1ec6a:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "de6e3a1ad52ea18660e7d1cec956fef166df091ec706d571edd161817593d6e5:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "20dfdbe7ca7e8f4caf547503e628cf7ed0fe44a5555109db2f79e7d347412d35:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "aae2f1af825f7959d40d2a6c37a0c738601328027ec86482b52a37d9701d2e1e:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "5b9a416ff6038751b1068fa439c22c220c88790a6274fb3a9b316c0f80a2e0e5:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "cc58af9f516a2e1c90938b0b190ce5b749160d45d13c8f865bb0970990503706:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "f9caab203fce0b1576f8adb073c26993d12454ff1fb44babf672385aaa620825:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "c73d52ebafd91b799d6041da27b6d23d9e578c9aac2538864c090ac24e9b22cb:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "21cba1616ea251776d35d6221ac29b1a544853ed2699eab1bd6eff5b3f68a4d8:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "b8582cfdd8f43be9715b4df4fdb41ee37d8970f88cfd5e5bc5cea36dff5d4ae9:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "f81c2187b63a7c5bfe94a0c2c78ff34e1741285ba7b4bb05e9b70e77d24e4712:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "0ce06bd17ecee5d25bbc11755a249b9f8a801515719be5eebbe1bc4f2b7fa116:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "0d64f1b03d9f65384c61194f360a51c9fe4e69ce3612e3e58f841e264da2fc18:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "31eba1b6e07c4bb53f02906bdd42fec130f9a48439a9dad0d003ed86a415248e:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "559186da209986a8065b44161776ab818b5900112e09fdf36035c6d3b2594f02:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "7b2e5d26c642b7c299fb3a3827fc6ad294d0c82bb248674a86d28a48744233dd:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "5aad6f1ff9b0e7cab8bccc98856ab7b9dfab48823931d67057eb7472eb23adf8:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "995e53502debe07f6cdeb272bbe5734204cb6f37dde2a42ce6caf903f88d80da:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "7bcd6e6f942b345ebe408b80bf1cf3199428e22e65346f95dd10b467ed518073:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "06c87f6fd0cb3bcc5921f44f323063a3aaa65bf13231b9c447f7ffba5a3ed352:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "644299aad70c8e54890fc3c32f5e8f0dc7855516bad9fc95b6b39495e6ed338e:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "b9ba68afe6b77cdbc31441e52c52826cbd0ba742ebf22eb8b034a37cc2bfa7d8:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "b60331549f1d2e2256bf42fd4e2190715d0780c2c5b8e6cc34be63dc52a93277:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "cd4c4a3186f0e3aff3821b3fa93b5bea84ad3ee3a3551bebd5ae1ee9567310c0:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "ffc099ece8290153de32d03f2cffc698fc2f961255853b7707a95928c535d0a5:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "111514212f5a7e729ee270cc300a6f3415502248ca96bfafb53ad15149c11414:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "306fbc47bcaa240e5b48322a2f19569dd637e0fbe41bbe594b7d14c83f031698:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "9ed133e25dd15d98bdb19ab8f97fb7fed47f1c6ef85dd4582bf61080d06d6220:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "2af044b5e34c769159b4cee8a4fe0f8dd87ae76d1831a34e8462ee082398df15:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "32423acddb1bde22eb73454d4815a47fe04d2a14d5f156f1bda4004b28fda536:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "2645665d10b189d9afd636223def74e6752362d45d4569c1f64dcea7c880927b:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "d1d9ac27625c674c2121b6a49e7e7662401809056ff858e3fb542d881f4c276f:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "f9ba174dec81d492d3fea6a5de8fe9d7c5909e64c156ce6972da68a94a3a5b0d:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "d412d713aaf6bd0bd72f3c540a93d604a21c2fbc0bcc5eeb0d6a57dd8ccf1a20:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "7864ff3d4a1d6f9d9b4cf0eae3ad527e456ab8370098e5d5b2383500fc400ecc:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "1d1a3eb1a2c5f2286ad2ec39826a211541e357626e1597bb92047a1b3ef70ab5:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "201d55b5aa897f90dcade90ce167232eeee4158b45a2b6fd13aa15fff775843b:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "686893717ffb1fe7ba9de9c56fbc922fc4d31bd6e8c67ca86a168319d0b50a23:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9",
        "c6bca8b921f17c4b565de0e8ec9e47f2bd51063818983cab0c9b32b3bfe13bea:1fc3d6d9c5f77c38f22d92e1b23519d35e91d7f2a3d7a6ff061b24eb8252f2a9"
    ];
    const string CapturedLevelThirteenFirstMoveInput =
        "51b4ba6992aea5654d223ae9032c851bc2f743611cf4fef322d6034f84614e5f:8b1977ff1a468456fa19441b3fad846b503e0d3c915fc1fe567e2c4115ad3ea3";
    const string CapturedLevelThirteenFourthMoveInput =
        "083bb3a07576c65d5468efa5a3f13505574a43259bd30cd587327e5d5cbc983d:fbc58e787994187e1a4c3008c217da123a089fbe7db149950125683cce7b364b";
    const string CapturedLevelThirteenSlowTrapInput =
        "dd9c27866443d7c05eac4545d57e7b2461c95b4a3eba4b99125d800b393c8cc7:fbc58e787994187e1a4c3008c217da123a089fbe7db149950125683cce7b364b";
    const string CapturedLevelThirteenSlowTrapFollowupInput =
        "a18db1d1f0f0261128066ce2a4e7cc00dc862b2858353e4f66243a9645764900:0207e07babddaaf4ae114ba5a00ab1b30ddd7b18644de2f746572b043580e778";
    const string CapturedLevelElevenSecretSearchInput =
        "b6b0c792dc570ff1e2788b4079e18086840c7b444c41d706c442ffb7c6e5cdcc:0cca560695c389b718864d98489aafc4b7d4e36842e20aebeeb52829e683ff91";
    const string CapturedLevelElevenWallBlockedInput =
        "f5839dd3da0892d7e184ef652d10b815edd2c878c345f1bb44d0622f8f2ab083:cf56fe96bb99f48b179a89b89c5e7fdd75a05dc4145a6545323aadac6486c78a";
    static readonly (string Input, ushort Action)[] CapturedLevelElevenContinuationInputs =
    [
        (CapturedLevelElevenWallBlockedInput, 7),
        ("b74945f8a658e978709a73fa595d661ded0fde45b37c2f34c533b47b66fa3f85:b15331833fa937bb22a6cfe2bc1313ed8e532dfc0a56e08431c7eb9d35c9a0b3", 7),
        ("441b2304186a9480ffd35414cd279d850d0e61a3e87063ac863b038dc88fd6e2:b2166ec20477a8eb6d977c88e71f090422adbc1a8dbd2d5fdb6e7c578ecd23ac", 7),
        ("bb9eb477eec68a9f587f56a386ff73b0456d6ebe5786d8841485d3e334d7f8a2:3ff1e804b53b611b58779e4a53f8ebb73dfc1d62f90c5b89d1147ece90e08952", 5),
        ("29b0a028462ee4f5d83fe5729baf55334f1e7d194f108b74cde2df1f71f6acff:dadb745fd077ede7d225e01ae9521264c44ae5fd7ce5f06d0bfa69e59c35923a", 5)
    ];
    static readonly HashSet<string> CapturedLevelSixSecondMoveInputs = new(StringComparer.Ordinal)
    {
        "2dd7576b4a8bcb85ac927fb1cb82b79170e2854e075528b784936504aea32bd2:3378a39d3dc838c60d5dc89007f8bee434f1cb6b3659d132d3247480965409e6",
        "e992afe7218b5dea9b7b57e10cb0a78ea0ebadad9b67ee011d6b3aea6136c505:ade1441d4467196f38790747f1dce425c77e6af0968283238c0ecc3c942e07b8",
        "c82f3945bf88d7366d878eff9881cf2865b3092e976780a3cd6be04fb305ff83:7dca9bdc59c7d34d44710c1975314e7f735804b049a65d17cd525aaec48b8386",
        "d456a94e094a80023a83b3c319fae72fe2fcda0d6a38f937acddfb68235b9c19:7dca9bdc59c7d34d44710c1975314e7f735804b049a65d17cd525aaec48b8386"
    };
    const string CapturedLevelSixTrollBumpInput =
        "901c2ed629fb4ca707e24063e78319fe930d61603ebcbacbed4cf71ba1d6cc92:03afcbca9cc20a04cca6d23de9ceb8aff23a045c5f592d563878dc0965051d1d";
    const string CapturedLevelSixFourthMoveInput =
        "23016ee9494eab81779c1ffbc3ead98ff106e34b0d68bc1d7c43630123ab77bb:1fe9a58cf09a0442d2a1eec19e1a73d7d5dcd5691401025b072380abde60c809";
    static readonly HashSet<string> CapturedLevelSixThirdMoveInputs = new(StringComparer.Ordinal)
    {
        "09f7df02ba394970dc8048e03877c7bf7a268ba5aa70848a4ea2898416531eee:e6769b05885d80216a4012eb0854d5affba440534861c5eeac040b10bb909845",
        "1e0a67a8f2678773fb026061b1b2336f45a78e45ef79ca188b0979491e88c937:e6769b05885d80216a4012eb0854d5affba440534861c5eeac040b10bb909845",
        "1ec9d481472a7dd5794f861d43ab6286d68c14f313866704660b97d75a196d85:e6769b05885d80216a4012eb0854d5affba440534861c5eeac040b10bb909845",
        "2164020ebdfc24b4a1c0fb7dc6ab14abb184f24e016f3d09e8ddc05da4f3ab34:5101550395ee205439a1565b34ada9df675c302e39a82695f2fa8b8740160373",
        "2dd7576b4a8bcb85ac927fb1cb82b79170e2854e075528b784936504aea32bd2:3378a39d3dc838c60d5dc89007f8bee434f1cb6b3659d132d3247480965409e6",
        "449c2674c291a7485dc250adb95f261c26939eba82867b12bf09f2985431f79d:2264385b82b2648877997affc97908163c385c28498fa69039ab7287a5870456",
        "45130c77c4a6fd420529d814c4f191712ac9089f20c66b232a4974dee2c02a8a:2264385b82b2648877997affc97908163c385c28498fa69039ab7287a5870456",
        "4cc1c238a25f943ee24e03cea78589add32baf09b5109816d7189e407b0004f8:2264385b82b2648877997affc97908163c385c28498fa69039ab7287a5870456",
        "4fc94faf199046535614faa2ded79975561600369bae5f7605a8cd26b5b5309f:2264385b82b2648877997affc97908163c385c28498fa69039ab7287a5870456",
        "54de29f5318ad799f4a4d2223a55e8c3d309bafb1ab2bf87ba5b3bed056113b3:5101550395ee205439a1565b34ada9df675c302e39a82695f2fa8b8740160373",
        "555f282159f0015e1184464343bbadd7b49288845bdbb632fa58ce01d4b82fe3:5101550395ee205439a1565b34ada9df675c302e39a82695f2fa8b8740160373",
        "5f1febc4b56a66b5ac2754c8e0e81f65b168f773001860cd3fd61492d16943e2:5101550395ee205439a1565b34ada9df675c302e39a82695f2fa8b8740160373",
        "6f0c3f03cbc3f098fa3fb8df574563142ee4744ab76bb5d5ec198dd28f61f0c3:e6769b05885d80216a4012eb0854d5affba440534861c5eeac040b10bb909845",
        "76fba82afc77e4ffcab09d396e530cf7575f182125494a10c170ddb11971856c:5101550395ee205439a1565b34ada9df675c302e39a82695f2fa8b8740160373",
        "7ded583934e0220f9944e2bbd8912a0c1d6ac2bdc296b78152bafdf1651f8506:e6769b05885d80216a4012eb0854d5affba440534861c5eeac040b10bb909845",
        "8ee654fa7f0a6947eb5be3464122510cad205dc4f16faacfd8b162c998f0b42a:e6769b05885d80216a4012eb0854d5affba440534861c5eeac040b10bb909845",
        "be517682eaef991040fb22bb84d0d3669ea5c2a2ad1584457d172fe2a28354d9:e6769b05885d80216a4012eb0854d5affba440534861c5eeac040b10bb909845",
        "c15d905c45473d5ac1905f604cee36ef30ddc349abadcf61cf013dcfe32f9eee:e6769b05885d80216a4012eb0854d5affba440534861c5eeac040b10bb909845",
        "c82f3945bf88d7366d878eff9881cf2865b3092e976780a3cd6be04fb305ff83:7dca9bdc59c7d34d44710c1975314e7f735804b049a65d17cd525aaec48b8386",
        "d2f56ba1ef9a5a73c9352029f900990721823daebd1ea418882661e4befc86f0:2264385b82b2648877997affc97908163c385c28498fa69039ab7287a5870456",
        "d456a94e094a80023a83b3c319fae72fe2fcda0d6a38f937acddfb68235b9c19:7dca9bdc59c7d34d44710c1975314e7f735804b049a65d17cd525aaec48b8386",
        "e992afe7218b5dea9b7b57e10cb0a78ea0ebadad9b67ee011d6b3aea6136c505:ade1441d4467196f38790747f1dce425c77e6af0968283238c0ecc3c942e07b8",
    };
    static readonly HashSet<string> CapturedLevelSixFifthMoveInputs = new(StringComparer.Ordinal)
    {
        "23016ee9494eab81779c1ffbc3ead98ff106e34b0d68bc1d7c43630123ab77bb:1fe9a58cf09a0442d2a1eec19e1a73d7d5dcd5691401025b072380abde60c809",
        "bb30cd5d2492d987c4ca98fb4e8cde7204ede7024e35ebf89dca7ff947123025:51b04ebb8e225da5e3433dbc52ebf63149fb4009ef2674eee58d88ec4b9e4fea",
        "67fe5460a239068d03b839ae5463cf3c02bcbcb9828b4366da113cd47f931c25:51b04ebb8e225da5e3433dbc52ebf63149fb4009ef2674eee58d88ec4b9e4fea",
        "67cf2d4095b92e75288b12f1c40958d21a32c7299c300ecd935a221c2fe79a16:0d661f799575b930c5e69620de6729ad2a613d603db997b58547adfec75967a3",
        "04d04dbe57724d9bcb29c30e182ec778376747de69036afe5a0ab0951bf2ecf1:61a78f99fb709c6685536a8175a7a9ed23704857226fdc8ff387f78f90b14304",
        "97134add4b7036c51c67fe0fc0c715846fd6b03f3d9bbb90893524bb2a0e3615:51b04ebb8e225da5e3433dbc52ebf63149fb4009ef2674eee58d88ec4b9e4fea"
    };
    sealed record PendingLevelUpMelee(EpisodeTwoExperienceProgress Progress,
        RecoveredEpisodeTwoStartWorld World, ItemStore Items, byte ObjectIndex, ushort ActorHandle,
        string? DeathMessage, List<string> ProgressMessages);

    static readonly (ushort Slot, string Label)[] GearSlots =
    [
        (0, "Armor"), (1, "Bracers"), (2, "Weapon"), (3, "Ring (slot 3)"), (4, "Belt"), (5, "Shield"),
        (6, "Gauntlets"), (8, "Ring (slot 8)"), (9, "Boots"), (10, "Amulet"), (11, "Cloak"), (12, "Helmet")
    ];
    readonly NeImage image;
    RecoveredEpisodeTwoStartWorld world;
    readonly byte[] tileDefinitions;
    readonly byte[] tileCategories;
    readonly byte[] tileRevealMarkers;
    readonly byte[] terrainDefinitions;
    readonly Func<DateTime> readLocalClock;
    readonly StartupTimeZone startupTimeZone;
    readonly Dictionary<ushort, byte[]> generatedFloorCaches = new();
    readonly object gate = new();
    bool importedPartOne;
    readonly bool movementAllowed;
    bool coldStartConnector;
    bool coldLevelOneMovement;
    bool capturedLevelSixFloor;
    // shortcut: fresh level-six movement is admitted only through exact captured route frontiers; expand with new native routes.
    bool capturedLevelSixFreshEntry;
    string? capturedLevelSixFreshDataSha256;
    string? capturedLevelSixFreshHeapSha256;
    string? capturedLevelSixFreshFollowupDataSha256;
    string? capturedLevelSixFreshFollowupHeapSha256;
    string? capturedLevelSixFreshThirdDataSha256;
    string? capturedLevelSixFreshThirdHeapSha256;
    string? capturedLevelSixFreshFourthDataSha256;
    string? capturedLevelSixFreshFourthHeapSha256;
    string? capturedLevelSixFreshFifthDataSha256;
    string? capturedLevelSixFreshFifthHeapSha256;
    string? capturedLevelSixFreshSixthDataSha256;
    string? capturedLevelSixFreshSixthHeapSha256;
    string? capturedLevelSixFreshSeventhDataSha256;
    string? capturedLevelSixFreshSeventhHeapSha256;
    string? capturedLevelSixFreshEighthDataSha256;
    string? capturedLevelSixFreshEighthHeapSha256;
    string? capturedLevelSixFreshNinthDataSha256;
    string? capturedLevelSixFreshNinthHeapSha256;
    string? capturedLevelSixFreshTenthDataSha256;
    string? capturedLevelSixFreshTenthHeapSha256;
    string? capturedLevelSixFreshEleventhDataSha256;
    string? capturedLevelSixFreshEleventhHeapSha256;
    string? capturedLevelSixFreshTwelfthDataSha256;
    string? capturedLevelSixFreshTwelfthHeapSha256;
    string? capturedLevelSixFreshThirteenthDataSha256;
    string? capturedLevelSixFreshThirteenthHeapSha256;
    string? capturedLevelSixFreshFourteenthDataSha256;
    string? capturedLevelSixFreshFourteenthHeapSha256;
    string? capturedLevelSixFreshFifteenthDataSha256;
    string? capturedLevelSixFreshFifteenthHeapSha256;
    string? capturedLevelSixFreshSixteenthDataSha256;
    string? capturedLevelSixFreshSixteenthHeapSha256;
    string? capturedLevelSixFreshSeventeenthDataSha256;
    string? capturedLevelSixFreshSeventeenthHeapSha256;
    string? capturedLevelSixFreshEighteenthDataSha256;
    string? capturedLevelSixFreshEighteenthHeapSha256;
    string? capturedLevelSixFreshBumpDataSha256;
    string? capturedLevelSixFreshBumpHeapSha256;
    int capturedLevelSixSearchFollowupsRemaining;
    string? capturedLevelSixSearchFollowupDataSha256;
    string? capturedLevelSixSearchFollowupHeapSha256;
    bool capturedLevelSevenFloor;
    bool capturedLevelEightFloor;
    bool capturedLevelNineFloor;
    bool capturedLevelNineFollowup;
    bool capturedLevelNineMovementInProgress;
    string? capturedLevelNineDataSha256;
    string? capturedLevelNineHeapSha256;
    bool capturedLevelTenFloor;
    bool capturedLevelTenReturnDown;
    string? capturedLevelTenReturnDataSha256;
    string? capturedLevelTenReturnHeapSha256;
    string? capturedLevelTenDataSha256;
    string? capturedLevelTenHeapSha256;
    bool capturedLevelElevenFirstMove;
    string? capturedLevelElevenDataSha256;
    string? capturedLevelElevenHeapSha256;
    bool capturedLevelElevenSecondMove;
    string? capturedLevelElevenSecondDataSha256;
    string? capturedLevelElevenSecondHeapSha256;
    bool capturedLevelElevenThirdMove;
    string? capturedLevelElevenThirdDataSha256;
    string? capturedLevelElevenThirdHeapSha256;
    bool capturedLevelElevenThirdMoveBranch;
    string? capturedLevelElevenThirdMoveBranchDataSha256;
    string? capturedLevelElevenThirdMoveBranchHeapSha256;
    bool capturedLevelElevenFourthMove;
    string? capturedLevelElevenFourthDataSha256;
    string? capturedLevelElevenFourthHeapSha256;
    bool capturedLevelElevenFourthMoveBranch;
    string? capturedLevelElevenFourthMoveBranchDataSha256;
    string? capturedLevelElevenFourthMoveBranchHeapSha256;
    string? capturedLevelThirteenFifthMoveDataSha256;
    string? capturedLevelThirteenFifthMoveHeapSha256;
    string? capturedLevelThirteenSixthMoveDataSha256;
    string? capturedLevelThirteenSixthMoveHeapSha256;
    string? capturedLevelThirteenSeventhMoveDataSha256;
    string? capturedLevelThirteenSeventhMoveHeapSha256;
    string? capturedLevelThirteenSearchMoveInput;
    string? capturedLevelThirteenSearchEndpointFollowupInput;
    string? capturedLevelThirteenSearchFinalFollowupInput;
    string? capturedLevelThirteenSearchStairApproachInput;
    string? capturedLevelThirteenSearchStairNorthFollowupInput;
    string? capturedLevelThirteenSearchNorthRouteInput;
    byte capturedLevelThirteenNorthRouteStepsRemaining;
    bool capturedLevelThirteenSearchNorthEastPrefix;
    byte capturedLevelThirteenSearchSouthFollowupsRemaining;
    bool capturedLevelThirteenSearchSouthOnly;
    bool capturedLevelElevenFifthMove;
    string? capturedLevelElevenFifthDataSha256;
    string? capturedLevelElevenFifthHeapSha256;
    bool capturedLevelElevenSecretRouteTurn;
    bool capturedLevelTwelveFirstMove;
    bool capturedLevelTwelveFirstMoveTurn;
    bool capturedLevelTwelveSecondMove;
    bool capturedLevelTwelveSecondMoveTurn;
    bool capturedLevelTwelveThirdMove;
    bool capturedLevelTwelveThirdMoveTurn;
    bool capturedLevelTwelveFourthMove;
    bool capturedLevelTwelveFourthMoveTurn;
    bool capturedLevelTwelveRouteTurn;
    ushort? generatedFloorNextHandle;
    internal ushort? GeneratedFloorNextHandle => generatedFloorNextHandle;
    internal IReadOnlyDictionary<ushort, byte[]> GeneratedFloorCaches => generatedFloorCaches;
    byte[]? levelZeroCache;
    byte[]? levelOneCache;
    ushort nextCacheToken = 1;
    ushort nextGeneratedCacheHandle;
    ushort storyPage;
    string? storyText;
    string? storyTitle;
    byte[]? pendingSpecies136MessageData;
    bool pendingClairvoyanceTarget;
    bool pendingClairvoyanceSpellTarget;
    bool pendingLightTarget;
    bool pendingMagicArrowTarget;
    PendingLevelUpMelee? pendingLevelUpMelee;

    internal RecoveredEpisodeTwoStartWorld World => world;
    internal byte[]? LevelZeroCache => levelZeroCache;
    internal byte[]? LevelOneCache => levelOneCache;

    public EpisodeTwoStartSession(NeImage image, ReadOnlySpan<byte> attributes,
        StartupTimeZone? startupTimeZone = null)
        : this(image, EpisodeTwoStartWorldRecovery.Create(image, attributes), false, false, true, false, null,
            startupTimeZone)
    {
    }

    internal EpisodeTwoStartSession(NeImage image, RecoveredEpisodeTwoStartWorld world)
        : this(image, world, false)
    {
    }

    internal EpisodeTwoStartSession(NeImage image, RecoveredEpisodeTwoStartWorld world, bool showPartOneStory)
        : this(image, world, showPartOneStory, showPartOneStory)
    {
    }

    internal EpisodeTwoStartSession(NeImage image, RecoveredEpisodeTwoStartWorld world, bool importedPartOne, bool showPartOneStory)
        : this(image, world, importedPartOne, showPartOneStory, movementAllowed: true)
    {
    }

    internal EpisodeTwoStartSession(NeImage image, RecoveredEpisodeTwoStartWorld world, bool importedPartOne,
        bool showPartOneStory, bool movementAllowed, bool coldStartConnector = false,
        Func<DateTime>? readLocalClock = null, StartupTimeZone? startupTimeZone = null,
        IReadOnlyDictionary<ushort, byte[]>? generatedFloorCaches = null, bool capturedLevelEightFloor = false,
        bool capturedLevelNineFloor = false, bool capturedLevelTenFloor = false,
        ushort? generatedFloorNextHandle = null)
    {
        this.image = image;
        this.world = world;
        this.importedPartOne = importedPartOne;
        this.movementAllowed = movementAllowed;
        this.coldStartConnector = coldStartConnector;
        this.capturedLevelEightFloor = capturedLevelEightFloor;
        this.capturedLevelNineFloor = capturedLevelNineFloor;
        this.capturedLevelTenFloor = capturedLevelTenFloor;
        this.generatedFloorNextHandle = generatedFloorNextHandle;
        this.readLocalClock = readLocalClock ?? (() => DateTime.Now);
        this.startupTimeZone = startupTimeZone ?? StartupClockRules.ParseTimeZone(Environment.GetEnvironmentVariable("TZ"));
        if (generatedFloorCaches is not null)
            foreach (var pair in generatedFloorCaches) this.generatedFloorCaches.Add(pair.Key, pair.Value.ToArray());
        if (world.SavedLevelCaches is not null)
            foreach (var pair in world.SavedLevelCaches)
                if (!this.generatedFloorCaches.TryAdd(pair.Key, pair.Value.ToArray()))
                    throw new InvalidDataException($"Duplicate C2 saved-floor cache handle {pair.Key:x4}.");
        byte[] tiles = terrainDefinitions = image.Data(image.Segments[17]);
        tileRevealMarkers = Enumerable.Range(0, 256).Select(tile => tiles[0xF5 + tile * 4]).ToArray();
        nextGeneratedCacheHandle = 0xa000;
        for (int level = 0; level < 28; level++)
        {
            ushort handle = Word(world.Player.Data, 0x3d9c + level * 36);
            if (handle >= nextGeneratedCacheHandle && handle < 0xfffe)
                nextGeneratedCacheHandle = (ushort)(handle + 2);
        }
        tileDefinitions = Enumerable.Range(0, 256).Select(tile => tiles[0xF6 + tile * 4]).ToArray();
        tileCategories = Enumerable.Range(0, 256).Select(tile => tiles[0xF7 + tile * 4]).ToArray();
        if (showPartOneStory)
        {
            world.Player.Data[0x4FCE] = 1;
            world.Player.Data[0x4E35] = 1;
            storyPage = 1;
            storyText = ReadStoryPage(image, 1);
        }
        if (capturedLevelNineFloor) CaptureLevelNineMovementSource();
        if (capturedLevelTenFloor) CaptureLevelTenMovementSource();
    }

    public EpisodeTwoSessionSnapshot Snapshot()
    {
        lock (gate) return ReadState();
    }

    internal byte[] EncodeApplicationSave()
    {
        lock (gate)
        {
            RequireNoPendingLevelUpChoice();
            if (storyPage != 0) throw new NotSupportedException("Episode Two saves are unavailable while a story page is open.");
            if (pendingClairvoyanceTarget || pendingLightTarget || pendingMagicArrowTarget) throw new NotSupportedException("Episode Two saves are unavailable while a target is pending.");
            return EpisodeTwoApplicationSavePrefix.Encode(world, generatedFloorCaches, nextGeneratedCacheHandle);
        }
    }

    public EpisodeTwoMoveResult Move(ushort action)
    {
        lock (gate)
        {
            RequireNoPendingLevelUpChoice();
            byte[] data = world.Player.Data;
            RequireNoGlobParalysisAction(data);
            if (data[0x4FCE] == 4) throw new NotSupportedException("A dead Episode Two character cannot move.");
            if (storyPage != 0) throw new NotSupportedException("Continue the story before moving.");
            if (pendingClairvoyanceTarget || pendingLightTarget || pendingMagicArrowTarget) throw new NotSupportedException("Choose a map tile for the pending target first.");
            if (!movementAllowed) throw new NotSupportedException("Cold-start Episode Two application-save movement is not yet recovered.");
            ushort currentLevel = Word(data, 0x0096);
            if (currentLevel == 13 && action == 42)
            {
                string input = Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0, 0x6000))) + ":" + HashWorldHeap(world);
                if (generatedFloorNextHandle != 0x67b8 || input != CapturedLevelThirteenFourthMoveInput)
                    throw new NotSupportedException("C2 level-thirteen Search is recovered only from the captured 7/8/8 frontier.");
                EpisodeTwoMoveResult result = SearchGeneratedDungeonFloor(25);
                world.Player.Data[0x4e24] = world.Player.Data[0x4e22];
                world.Player.Data[0x4e25] = world.Player.Data[0x4e23];
                capturedLevelThirteenSearchMoveInput =
                    Convert.ToHexStringLower(SHA256.HashData(world.Player.Data.AsSpan(0, 0x6000))) + ":" + HashWorldHeap(world);
                capturedLevelThirteenSearchSouthFollowupsRemaining = 10;
                capturedLevelThirteenSearchSouthOnly = false;
                return result;
            }
            if (currentLevel == 6 && action == 42)
            {
                string dataHash = Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0, 0x6000)));
                string heapHash = HashWorldHeap(world);
                if (capturedLevelSixFreshEntry && capturedLevelSixFreshDataSha256 == dataHash &&
                    capturedLevelSixFreshHeapSha256 == heapHash)
                {
                    EpisodeTwoMoveResult result = SearchGeneratedDungeonFloor();
                    ClearLevelSixFreshMovement();
                    capturedLevelSixSearchFollowupsRemaining = 10;
                    capturedLevelSixSearchFollowupDataSha256 = Convert.ToHexStringLower(SHA256.HashData(world.Player.Data.AsSpan(0, 0x6000)));
                    capturedLevelSixSearchFollowupHeapSha256 = HashWorldHeap(world);
                    return result;
                }
                if (capturedLevelSixSearchFollowupsRemaining > 0 && capturedLevelSixSearchFollowupDataSha256 == dataHash &&
                    capturedLevelSixSearchFollowupHeapSha256 == heapHash)
                {
                    EpisodeTwoMoveResult result = SearchGeneratedDungeonFloor();
                    capturedLevelSixSearchFollowupsRemaining--;
                    if (capturedLevelSixSearchFollowupsRemaining == 0) ClearLevelSixSearchFollowup();
                    else
                    {
                        capturedLevelSixSearchFollowupDataSha256 = Convert.ToHexStringLower(SHA256.HashData(world.Player.Data.AsSpan(0, 0x6000)));
                        capturedLevelSixSearchFollowupHeapSha256 = HashWorldHeap(world);
                    }
                    return result;
                }
                throw new NotSupportedException("C2 level-six Search is recovered only at the captured fresh entry and its ten captured follow-up Searches.");
            }
            if (currentLevel == 10 && capturedLevelTenFloor && action == 42)
            {
                if (!IsCapturedLevelTenMovementSource())
                {
                    capturedLevelTenFloor = false;
                    capturedLevelTenDataSha256 = null;
                    capturedLevelTenHeapSha256 = null;
                    throw new NotSupportedException("C2 level-ten Search requires the exact captured descent state.");
                }
                EpisodeTwoMoveResult result = SearchGeneratedDungeonFloor();
                capturedLevelTenFloor = false;
                capturedLevelTenDataSha256 = null;
                capturedLevelTenHeapSha256 = null;
                return result;
            }
            if (currentLevel == 6 && action is >= 1 and <= 8 && !capturedLevelSixFloor && !capturedLevelSixFreshEntry)
                throw new NotSupportedException("C2 level-six movement requires a captured cached return floor or an admitted fresh-entry action.");
            if (currentLevel == 10 && action is >= 1 and <= 10)
            {
                EpisodeTwoMoveResult result = MoveGeneratedDungeonFloor(action);
                if (capturedLevelTenFloor && !IsCapturedLevelTenMovementSource())
                {
                    capturedLevelTenFloor = false;
                    capturedLevelTenDataSha256 = null;
                    capturedLevelTenHeapSha256 = null;
                }
                return result;
            }
            if (currentLevel == 9 && capturedLevelNineFloor && action is >= 1 and <= 8)
            {
                if (!IsCapturedLevelNineMovementSource())
                {
                    ClearCapturedLevelNineMovement();
                    throw new NotSupportedException("C2 level-nine movement is recovered only from the captured descent state.");
                }
                EpisodeTwoMoveResult result;
                capturedLevelNineMovementInProgress = true;
                try { result = MoveGeneratedDungeonFloor(action); }
                finally { capturedLevelNineMovementInProgress = false; }
                if (!IsCapturedLevelNineMovementSource())
                {
                    ClearCapturedLevelNineMovement();
                    if (action == 4 && currentLevel == 9)
                    {
                        capturedLevelNineFollowup = true;
                        CaptureLevelNineMovementSource();
                    }
                }
                return result;
            }
            if (currentLevel == 9 && capturedLevelNineFollowup && action is >= 1 and <= 8)
            {
                if (!IsCapturedLevelNineMovementSource())
                {
                    capturedLevelNineFollowup = false;
                    throw new NotSupportedException("C2 level-nine follow-up movement is recovered only from the captured action-four result state.");
                }
                if (action == 2)
                    throw new NotSupportedException("C2 level-nine action 4/action 2 reaches an unrecovered trapdoor-specific level-ten population path.");
                capturedLevelNineMovementInProgress = true;
                EpisodeTwoMoveResult result;
                try { result = MoveGeneratedDungeonFloor(action); }
                finally { capturedLevelNineMovementInProgress = false; }
                capturedLevelNineFollowup = false;
                capturedLevelNineDataSha256 = null;
                capturedLevelNineHeapSha256 = null;
                return result;
            }
            if (currentLevel == 10 && action == 42)
                throw new NotSupportedException("C2 level-ten Search is recovered only once from the captured descent state.");
            if (currentLevel == 11 && action is 9 or 10)
            {
                if (action == 10 && IsCapturedLevelElevenToTwelveSource())
                {
                    EpisodeTwoMoveResult result = MoveGeneratedDungeonStair(action);
                    capturedLevelTwelveFirstMove = IsCapturedLevelTwelveFirstMoveSource();
                    return result;
                }
                string dataHash = Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0, 0xD000)));
                string heapHash = HashWorldHeap(world);
                if (!capturedLevelElevenFirstMove || capturedLevelElevenDataSha256 != dataHash ||
                    capturedLevelElevenHeapSha256 != heapHash)
                    throw new NotSupportedException($"C2 level-eleven stair actions are recovered only from the captured entry state (data {Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0, 0x6000)))}, heap {heapHash}).");
                if (action == 9) return MoveGeneratedDungeonStair(action);
                return new(false, ReadState(), "No stairs down here");
            }
            if (currentLevel == 11 && action == 42)
            {
                string searchInput = Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0, 0x6000))) + ":" +
                    HashWorldHeap(world);
                if (searchInput != CapturedLevelElevenSecretSearchInput)
                    throw new NotSupportedException("C2 level-eleven Search is recovered only once from the captured secret-wall approach state.");
                capturedLevelElevenSecretRouteTurn = true;
                try
                {
                    EpisodeTwoMoveResult result = SearchGeneratedDungeonFloor(25);
                    world.Player.Data[0x4e24] = world.Player.Data[0x4e22];
                    world.Player.Data[0x4e25] = world.Player.Data[0x4e23];
                    return result;
                }
                finally { capturedLevelElevenSecretRouteTurn = false; }
            }
            if (currentLevel == 11 && action is >= 1 and <= 8)
            {
                string dataHash = Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0, 0xD000)));
                string heapHash = HashWorldHeap(world);
                string secretRouteInput = Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0, 0x6000)));
                if ($"{secretRouteInput}:{heapHash}" == CapturedLevelElevenWallBlockedInput)
                {
                    if (action is 4 or 5) return new(false, ReadState());
                }
                int continuationStep = Array.FindIndex(CapturedLevelElevenContinuationInputs,
                    input => input.Input == $"{secretRouteInput}:{heapHash}");
                if (continuationStep >= 0)
                {
                    if (action != CapturedLevelElevenContinuationInputs[continuationStep].Action)
                        throw new NotSupportedException("C2 level-eleven movement is recovered only for the captured exact stair-entry continuation actions.");
                    capturedLevelElevenSecretRouteTurn = true;
                    try { return MoveGeneratedDungeonFloor(action); }
                    finally { capturedLevelElevenSecretRouteTurn = false; }
                }
                int secretRouteStep = Array.IndexOf(CapturedLevelElevenSecretRouteInputs, $"{secretRouteInput}:{heapHash}");
                if (secretRouteStep >= 0)
                {
                    if (action != 7)
                        throw new NotSupportedException("C2 level-eleven movement is recovered only for captured first through fourth actions, five action1 continuations and repeated blocked action1 from its unchanged state or the captured westward secret-wall approach.");
                    capturedLevelElevenSecretRouteTurn = true;
                    try { return MoveGeneratedDungeonFloor(action); }
                    finally { capturedLevelElevenSecretRouteTurn = false; }
                }
                if (capturedLevelElevenFirstMove && capturedLevelElevenDataSha256 == dataHash &&
                    capturedLevelElevenHeapSha256 == heapHash)
                {
                    EpisodeTwoMoveResult result = MoveGeneratedDungeonFloor(action);
                    capturedLevelElevenFirstMove = false;
                    capturedLevelElevenDataSha256 = null;
                    capturedLevelElevenHeapSha256 = null;
                    capturedLevelElevenSecondMove = true;
                    capturedLevelElevenSecondDataSha256 = Convert.ToHexStringLower(
                        SHA256.HashData(world.Player.Data.AsSpan(0, 0xD000)));
                    capturedLevelElevenSecondHeapSha256 = HashWorldHeap(world);
                    return result;
                }
                if (action is >= 2 and <= 8 && capturedLevelElevenSecondMove &&
                    capturedLevelElevenSecondDataSha256 == dataHash && capturedLevelElevenSecondHeapSha256 == heapHash)
                {
                    EpisodeTwoMoveResult result = MoveGeneratedDungeonFloor(action);
                    capturedLevelElevenSecondMove = false;
                    capturedLevelElevenSecondDataSha256 = null;
                    capturedLevelElevenSecondHeapSha256 = null;
                    capturedLevelElevenThirdMoveBranch = true;
                    capturedLevelElevenThirdMoveBranchDataSha256 = Convert.ToHexStringLower(
                        SHA256.HashData(world.Player.Data.AsSpan(0, 0xD000)));
                    capturedLevelElevenThirdMoveBranchHeapSha256 = HashWorldHeap(world);
                    return result;
                }
                if (capturedLevelElevenThirdMoveBranch && capturedLevelElevenThirdMoveBranchDataSha256 == dataHash &&
                    capturedLevelElevenThirdMoveBranchHeapSha256 == heapHash && action is >= 1 and <= 8 &&
                    (action != 1 || !capturedLevelElevenThirdMove))
                {
                    EpisodeTwoMoveResult result = MoveGeneratedDungeonFloor(action);
                    capturedLevelElevenThirdMoveBranch = false;
                    capturedLevelElevenThirdMoveBranchDataSha256 = null;
                    capturedLevelElevenThirdMoveBranchHeapSha256 = null;
                    capturedLevelElevenThirdMove = false;
                    capturedLevelElevenThirdDataSha256 = null;
                    capturedLevelElevenThirdHeapSha256 = null;
                    capturedLevelElevenFourthMoveBranch = true;
                    capturedLevelElevenFourthMoveBranchDataSha256 = Convert.ToHexStringLower(
                        SHA256.HashData(world.Player.Data.AsSpan(0, 0xD000)));
                    capturedLevelElevenFourthMoveBranchHeapSha256 = HashWorldHeap(world);
                    return result;
                }
                if (action == 1 && capturedLevelElevenSecondMove &&
                    capturedLevelElevenSecondDataSha256 == dataHash && capturedLevelElevenSecondHeapSha256 == heapHash)
                {
                    EpisodeTwoMoveResult result = MoveGeneratedDungeonFloor(action);
                    capturedLevelElevenSecondMove = false;
                    capturedLevelElevenSecondDataSha256 = null;
                    capturedLevelElevenSecondHeapSha256 = null;
                    capturedLevelElevenThirdMove = true;
                    capturedLevelElevenThirdDataSha256 = Convert.ToHexStringLower(
                        SHA256.HashData(world.Player.Data.AsSpan(0, 0xD000)));
                    capturedLevelElevenThirdHeapSha256 = HashWorldHeap(world);
                    capturedLevelElevenThirdMoveBranch = true;
                    capturedLevelElevenThirdMoveBranchDataSha256 = capturedLevelElevenThirdDataSha256;
                    capturedLevelElevenThirdMoveBranchHeapSha256 = capturedLevelElevenThirdHeapSha256;
                    return result;
                }
                if (action == 1 && capturedLevelElevenThirdMove &&
                    capturedLevelElevenThirdDataSha256 == dataHash && capturedLevelElevenThirdHeapSha256 == heapHash)
                {
                    EpisodeTwoMoveResult result = MoveGeneratedDungeonFloor(action);
                    capturedLevelElevenThirdMove = false;
                    capturedLevelElevenThirdDataSha256 = null;
                    capturedLevelElevenThirdHeapSha256 = null;
                    capturedLevelElevenThirdMoveBranch = false;
                    capturedLevelElevenThirdMoveBranchDataSha256 = null;
                    capturedLevelElevenThirdMoveBranchHeapSha256 = null;
                    capturedLevelElevenFourthMove = true;
                    capturedLevelElevenFourthDataSha256 = Convert.ToHexStringLower(
                        SHA256.HashData(world.Player.Data.AsSpan(0, 0xD000)));
                    capturedLevelElevenFourthHeapSha256 = HashWorldHeap(world);
                    capturedLevelElevenFourthMoveBranch = true;
                    capturedLevelElevenFourthMoveBranchDataSha256 = capturedLevelElevenFourthDataSha256;
                    capturedLevelElevenFourthMoveBranchHeapSha256 = capturedLevelElevenFourthHeapSha256;
                    return result;
                }
                if (capturedLevelElevenFourthMoveBranch && capturedLevelElevenFourthMoveBranchDataSha256 == dataHash &&
                    capturedLevelElevenFourthMoveBranchHeapSha256 == heapHash && action is >= 1 and <= 8 &&
                    (action != 1 || !capturedLevelElevenFourthMove))
                {
                    EpisodeTwoMoveResult result = MoveGeneratedDungeonFloor(action);
                    capturedLevelElevenFourthMoveBranch = false;
                    capturedLevelElevenFourthMoveBranchDataSha256 = null;
                    capturedLevelElevenFourthMoveBranchHeapSha256 = null;
                    capturedLevelElevenFourthMove = false;
                    capturedLevelElevenFourthDataSha256 = null;
                    capturedLevelElevenFourthHeapSha256 = null;
                    return result;
                }
                if (action == 1 && capturedLevelElevenFourthMove &&
                    capturedLevelElevenFourthDataSha256 == dataHash && capturedLevelElevenFourthHeapSha256 == heapHash)
                {
                    EpisodeTwoMoveResult result = MoveGeneratedDungeonFloor(action);
                    capturedLevelElevenFourthMove = false;
                    capturedLevelElevenFourthDataSha256 = null;
                    capturedLevelElevenFourthHeapSha256 = null;
                    capturedLevelElevenFourthMoveBranch = false;
                    capturedLevelElevenFourthMoveBranchDataSha256 = null;
                    capturedLevelElevenFourthMoveBranchHeapSha256 = null;
                    capturedLevelElevenFifthMove = true;
                    capturedLevelElevenFifthDataSha256 = Convert.ToHexStringLower(
                        SHA256.HashData(world.Player.Data.AsSpan(0, 0xD000)));
                    capturedLevelElevenFifthHeapSha256 = HashWorldHeap(world);
                    return result;
                }
                if (action == 1 && capturedLevelElevenFifthMove &&
                    capturedLevelElevenFifthDataSha256 == dataHash && capturedLevelElevenFifthHeapSha256 == heapHash)
                {
                    EpisodeTwoMoveResult result = MoveGeneratedDungeonFloor(action);
                    if (capturedLevelElevenFifthDataSha256 != Convert.ToHexStringLower(
                            SHA256.HashData(world.Player.Data.AsSpan(0, 0xD000))) ||
                        capturedLevelElevenFifthHeapSha256 != HashWorldHeap(world))
                    {
                        capturedLevelElevenFifthMove = false;
                        capturedLevelElevenFifthDataSha256 = null;
                        capturedLevelElevenFifthHeapSha256 = null;
                    }
                    return result;
                }
                else
                    throw new NotSupportedException("C2 level-eleven movement is recovered only for captured first through fourth actions, five action1 continuations and repeated blocked action1 from its unchanged state.");
            }
            string levelNineteenDataHash = Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0, 0x6000)));
            if (currentLevel == 20 && action == 9 &&
                levelNineteenDataHash == "2e7b79782e4e7f7706b01ce1593ca1b15c2ee4a265319a5a696cb62017c4a958" &&
                HashWorldHeap(world) == "74ebecfeabbc98a60fafd6c71853221a7a29768d348abee69394f57224638771" &&
                generatedFloorNextHandle == 0x6e96)
            {
                int stairCell = 0x0cf2 + (data[0x4e22] * 64 + data[0x4e23]) * 3;
                byte objectIndex = data[stairCell + 2];
                if (data[stairCell] != 0x12 || objectIndex == 0 ||
                    !world.MapObjects.TryGetValue(objectIndex, out byte[]? mapObject) ||
                    !EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelTwentyHornedDevil(20,
                        new ItemStore(world, image).Record(Word(mapObject, 0))))
                    throw new NotSupportedException("C2 level-twenty arrival up-stair collision is not the captured Horned Devil state.");
                return BumpGeneratedFloorMelee(world, objectIndex,
                    allowCapturedLevelTwentyFirstMove: true, allowCapturedLevelTwentyArrivalAction9: true,
                    preserveLevelTwentyArrivalSpecies24Target: true);
            }
            if (currentLevel == 20 && action == 9 &&
                levelNineteenDataHash == "1fd0440f1616607fc9b6016e035d3f448148507db874a1a09a2b48bb04414f69" &&
                HashWorldHeap(world) == "1229631f122ef66c5ff411da46c2c14ea83b51b22ed8fe392472d7204bf7f873" &&
                generatedFloorNextHandle == 0x6e9a)
            {
                int stairCell = 0x0cf2 + (data[0x4e22] * 64 + data[0x4e23]) * 3;
                byte objectIndex = data[stairCell + 2];
                if (data[stairCell] != 0x12 || objectIndex == 0 ||
                    !world.MapObjects.TryGetValue(objectIndex, out byte[]? mapObject) ||
                    !EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelTwentyHornedDevil(20,
                        new ItemStore(world, image).Record(Word(mapObject, 0))) ||
                    ItemStore.Word(new ItemStore(world, image).Record(Word(mapObject, 0)), 10) != 0x0487)
                    throw new NotSupportedException("C2 repeated level-twenty arrival action9 is not the captured overlapping Horned Devil state.");
                return BumpGeneratedFloorMelee(world, objectIndex,
                    allowCapturedLevelTwentyFirstMove: true, allowCapturedLevelTwentyArrivalAction9: true);
            }
            if (currentLevel == 20 && action == 5 &&
                levelNineteenDataHash == "f18a2f1c8716c944a7f549e20c52084f4989b70732e4747248c3569d851207b0" &&
                HashWorldHeap(world) == "c33410a7fbf8caf09de567a355027ba0a43706d40277960ad2a01cab8794be0b" &&
                generatedFloorNextHandle == 0x6e96)
                return MoveGeneratedDungeonFloor(action, capturedLevelTwentyFirstMove: true);
            if (currentLevel == 20 && action == 5 &&
                levelNineteenDataHash == "120f23db6b0c419bca8a6d1f9bc37869d8d3d17729f756cbe3c7f5c085938bd1" &&
                HashWorldHeap(world) == "5750b4d33807f2ab987fc174a63d8e5b57b2100cd81f63e6305fab9afcb8aa5f" &&
                generatedFloorNextHandle == 0x6e96)
                return MoveGeneratedDungeonFloor(action, capturedLevelTwentyFirstMove: true);
            if (currentLevel == 20 && action == 1 &&
                levelNineteenDataHash == "5e6ee3d6e3630404add493a178ea80d5127d358f69c60b2196956e337d0fc820" &&
                HashWorldHeap(world) == "3178b97b3661fbdbfa9fc12dd041c9eb98e2f413b7b52b75e1982796ae99fcbe" &&
                generatedFloorNextHandle == 0x6e96)
                return MoveGeneratedDungeonFloor(action, capturedLevelTwentySecondFrontier: true);
            if (currentLevel == 20 && action == 1 &&
                levelNineteenDataHash == "b6744b2e633b5abac1ce963590edd844d38815c08cae417baf203605f538e39f" &&
                HashWorldHeap(world) == "89ba465b8093b92488093cd5a3566a3e2f795514a21ced9d6616a4829f15889f" &&
                generatedFloorNextHandle == 0x6e96)
                return MoveGeneratedDungeonFloor(action, capturedLevelTwentyFirstMove: true);
            if (currentLevel == 20 && action is >= 1 and <= 8 &&
                levelNineteenDataHash == "458cba87d44f9fdd892fb619d460581573db08f05faecb2fa564bdd5a22e944f" &&
                HashWorldHeap(world) == "ccc783e7c26e21f359bc97e088c37c2daf4499d2e98e88c3d44f8253edd60772" &&
                generatedFloorNextHandle == 0x6e96)
            {
                if (action is 2 or 3 or 4 or 6 or 7 or 8) return new(false, ReadState());
                if (action is 1 or 5)
                    return MoveGeneratedDungeonFloor(action, capturedLevelTwentyThirdFrontier: true);
            }
            if (currentLevel == 20 && action is >= 1 and <= 8 &&
                levelNineteenDataHash == "0c6572ff1cd689728b2c1c20eff99600a5912735431f8217e45d45cd08c278ba" &&
                HashWorldHeap(world) == "4b9bda4d8b46b3411ba8dcc5858da58390a551574399222b605060bebaf7fe68" &&
                generatedFloorNextHandle == 0x6e96)
            {
                if (action is 2 or 3 or 4 or 6 or 7 or 8) return new(false, ReadState());
                if (action is 1 or 5)
                    return MoveGeneratedDungeonFloor(action, capturedLevelTwentyFourthFrontier: true);
            }
            if (currentLevel == 20 && action is >= 1 and <= 8 &&
                levelNineteenDataHash == "8c9cda1fd097674cb0b47b9b00579f8f912a71cf108efd1ea30c5cf5a054b19b" &&
                HashWorldHeap(world) == "683610c71e4270fc150f713b10d849eac4a575e9c830a50cd65b48f861369f63" &&
                generatedFloorNextHandle == 0x6e96 || currentLevel == 20 && action is >= 1 and <= 8 &&
                levelNineteenDataHash == "55a9cce406b8a533878124def6c7bd0f0036c3f82ed410224217680c6842a075" &&
                HashWorldHeap(world) == "59f4ed12a3431887a293f5af401e084d305df3d4c0a028cfbc5b050f04a7baf5" &&
                generatedFloorNextHandle == 0x6e96)
                return MoveGeneratedDungeonFloor(action, capturedLevelTwentyFifthFrontier: true);
            if (currentLevel == 20 && action is >= 1 and <= 8 && generatedFloorNextHandle == 0x6e96 &&
                (levelNineteenDataHash, HashWorldHeap(world)) is
                    ("d3910e22b795f97baf6da6fbbed3bd837a3765816e808f555ad1a9a0f970f9c3", "3b9bcf5b8128ce7a22f86928e70f93b896a51bcc5d121316820b612cf3204022") or
                    ("a01010719eb88b4d62b97c547e848dbc38e99a1b141f73d21d88bfe7104c402a", "2f1647ec50f6b12be31720e82df785b613473d99d16435a524d754de0fe53c28") or
                    ("b892031336ec35994feea16a1f9f51b31b75d75c8f3f97dec6b14af3e017531e", "cf5c7df688ae4d2ff75540dd63840f940b693443727ac53e02cf71afdb1c1b8c"))
                return MoveGeneratedDungeonFloor(action, capturedLevelTwentySixthFrontier: true);
            if (currentLevel == 20 && action is >= 1 and <= 8 && generatedFloorNextHandle == 0x6e96 &&
                (levelNineteenDataHash, HashWorldHeap(world)) is
                    ("c5acf3925c03b3946925187b0080e34bf539e2188249940b75e125b2c94b3725", "e257b962637bde6c755035acbc7e5a0a62fa4234fc350261bbf42f646daa4621") or
                    ("9f2c8770ce26902140ad130663614584e2d337f5302a80da12cca83745657fe3", "fcee3eb550aff157c265f39a2dc06d752798597569acb8c1893e49cc120251b4") or
                    ("f3d81c2fdd017e7a1608ce0e6cd831c6e47f04177581ec4f84542289ff30b225", "96bb53919d33b4a237f6bc82ac4214b8e33562832629d386880f4ed4b086bc5f") or
                    ("ffe20a08cd95bf4f2747d8994f4aa890b1d008de2fee475fb09176bd85b90571", "42756281ff7e0cde47521749e97f55a12b35f858a8e3ac0a00c026b25ccb44fa") or
                    ("120b1196cafdf6d25b1c78c086e45f3a1d43e3ec2780da1ca1d9f561f1d84e59", "fea9abc2605c035c05be028bdde954fcc6d8a718e904d19abd64d9d53a30453a") or
                    ("59720b733aef2d6d24c79781b749fe13b203dc778170a346b9caaa761d0da77a", "1b587467f0a4ce5b3e9b69cdfb41c85913e2ec5f335510a688fa5dbb5d30602a") or
                    ("4150a92862b9f44b4f26a2bc28cb217ec3f36d93747ccecbed4d3ae1e5ead70d", "3332e70afe5bde3fd1e92803c7b90625ce7bfd6abd8a6a1f502ebd8abbd478fc"))
                return MoveGeneratedDungeonFloor(action, capturedLevelTwentySeventhFrontier: true);
            if (currentLevel == 20 && action is >= 1 and <= 8 && generatedFloorNextHandle == 0x6e96 &&
                (levelNineteenDataHash, HashWorldHeap(world)) is
                    ("8f0ceedc6145cd851024df222beaaaaefdb5fff65f568852f8a3e842cc839701", "51f8d99410283107cd17c6bfe4b2c233635e1be36304184ea9cbaf1b025bfb35") or
                    ("6ee86b9c973a8a7ce678f8f9bd48d5d41f8232269598098187767cc4e39103df", "7662f9bd820dd1baca15ffccf3faf6f48ba36d4d67047b9efe4fd6522a8b7d1a") or
                    ("c093a15bddf299c759276dd4d234632dd54a4e6eebd9f26aa7bac69f343bae0d", "01251ca833a6a72037d4db21a97406ff826559e0bd60a8edce0cddb2a0cd9f2b") or
                    ("789a941fff090075355e5976d4c539eb0bdecc7cdca42c80db324974ea283694", "1cb30a2b50ea79f932020457317221d65733ef8a6dad0c22f7cca37fde45cbae") or
                    ("e88d213dd6fb9cf5b19777843e0ec6ce714e69544c7673cdd5daba1bb8fe2d76", "ba807d1fc8603257617dd9c11a10935a4c25538cf0ea14ff8d1584d1df3a5efa") or
                    ("95bd88e8f44ee78ee763f0e5fadec58e8b7e1a611f601770d74c722608a87ec3", "bddd5970936e512be277f74a4822747530ad3c689e632c80d895175655bcb3cd") or
                    ("471927e1a30b743a43db20f1f294daa9988708bc4ff3ff9d59f497288b94a84f", "881ca2745ff1fb953cbba40e4e7d828768f396a12d0d5aa1523d4996a6e53b3c") or
                    ("7ac4e29df962a9f1b4c4075b1751932d7a7a77b3920595447a25fc2015dd7042", "ee5aa85a8d9a88d7462105e87d25ef72c70411200520f3a7230407f48f461c22") or
                    ("00b2dde43cc79d459626787a7e7102c4cf5139d49924b3d292119d64d7552d6d", "b68f42942efe6d101cab3fd908554a9b522b0ca23fa5bb7c8fd091f12eda3495") or
                    ("6c64a01f40354bb7323901da963d39ec9d1564f564c8d0e62c68e83c8c576d71", "ea36ea5eddc41356792cfe34a0aaf6f371fcc35c878ff03a16086afa618a5928") or
                    ("cb2e198ad715fd3550cb63b1a04c8f33e7254e313d5f5b9ce665fe08a2a0ce5e", "d49f25bcd4c72c8ad02bb0335cf09e0eec9e9d22e637f5e41a24ede8ea620773") or
                    ("9f1416d5bddc559829fd9be8bcaa92e18091c2e6a22028b44eb2594aefbdbafa", "59a4c3227b02574fa96838c51774bb919ff8aa52ba3f620c132dff454b42ea1e"))
                return MoveGeneratedDungeonFloor(action, capturedLevelTwentySeventhFrontier: true);
            if (currentLevel == 20 && action is >= 1 and <= 8 && generatedFloorNextHandle == 0x6e96 &&
                IsCapturedLevelTwentyEighthFrontier(levelNineteenDataHash, HashWorldHeap(world)))
                return MoveGeneratedDungeonFloor(action, capturedLevelTwentySeventhFrontier: true);
            if (currentLevel == 20 && action is >= 1 and <= 8 && generatedFloorNextHandle == 0x6e96 &&
                IsCapturedLevelTwentyTenthFrontier(levelNineteenDataHash, HashWorldHeap(world)))
                return MoveGeneratedDungeonFloor(action, capturedLevelTwentySeventhFrontier: true,
                    capturedLevelTwentyTenthFrontier: true);
            if (currentLevel == 20 && action is >= 1 and <= 8 && generatedFloorNextHandle == 0x6e96 &&
                IsCapturedLevelTwentyEleventhFrontier(levelNineteenDataHash, HashWorldHeap(world)))
                return MoveGeneratedDungeonFloor(action, capturedLevelTwentySeventhFrontier: true,
                    capturedLevelTwentyTenthFrontier: true, capturedLevelTwentyEleventhFrontier: true);
            if (currentLevel == 20 && action is >= 1 and <= 8 && generatedFloorNextHandle == 0x6e96 &&
                IsCapturedLevelTwentyNinthFrontier(levelNineteenDataHash, HashWorldHeap(world)))
                return MoveGeneratedDungeonFloor(action, capturedLevelTwentySeventhFrontier: true);
            if (currentLevel == 20 && action is >= 1 and <= 8 &&
                levelNineteenDataHash == "2e7b79782e4e7f7706b01ce1593ca1b15c2ee4a265319a5a696cb62017c4a958" &&
                HashWorldHeap(world) == "74ebecfeabbc98a60fafd6c71853221a7a29768d348abee69394f57224638771" &&
                generatedFloorNextHandle == 0x6e96)
            {
                if (action is 2 or 3 or 4 or 6 or 7 or 8)
                    return new(false, ReadState());
                if (action is 1 or 5)
                    return MoveGeneratedDungeonFloor(action, capturedLevelTwentyFirstMove: true);
                throw new NotSupportedException("C2 level-twenty first movement reaches unrecovered actor turns or map-object paths.");
            }
            if (currentLevel == 20 && action == 5 &&
                levelNineteenDataHash == "b6744b2e633b5abac1ce963590edd844d38815c08cae417baf203605f538e39f" &&
                HashWorldHeap(world) == "89ba465b8093b92488093cd5a3566a3e2f795514a21ced9d6616a4829f15889f" &&
                generatedFloorNextHandle == 0x6e96)
                return MoveGeneratedDungeonFloor(action, capturedLevelTwentyFirstMove: true);
            string levelNineteenHeapHash = HashWorldHeap(world);
            if (currentLevel == 19 && action is >= 1 and <= 8 &&
                EpisodeTwoLevelNineteenNinthInputs.Values.Contains(
                    $"{levelNineteenDataHash}:{levelNineteenHeapHash}:{generatedFloorNextHandle:x4}"))
                return MoveGeneratedDungeonFloor(action, capturedLevelNineteenFirstMove: true);
            if (currentLevel == 19 && action is >= 1 and <= 8 &&
                EpisodeTwoLevelNineteenEighthInputs.Values.Contains(
                    $"{levelNineteenDataHash}:{levelNineteenHeapHash}:{generatedFloorNextHandle:x4}"))
                return MoveGeneratedDungeonFloor(action, capturedLevelNineteenFirstMove: true);
            if (currentLevel == 19 && EpisodeTwoLevelNineteenDownStairInputs.Values.Contains(
                    $"{levelNineteenDataHash}:{levelNineteenHeapHash}:{generatedFloorNextHandle:x4}:{action:x2}"))
                return MoveGeneratedDungeonFloor(action, capturedLevelNineteenFirstMove: true,
                    capturedLevelNineteenDownStairRoute: true);
            if (currentLevel == 19 && action is >= 1 and <= 8 &&
                (generatedFloorNextHandle is 0x6d5e or 0x6d60) &&
                (levelNineteenHeapHash is
                    "a56d83aa72cb3a48c2eb060edf9af36edecc8ee250f0febe910de3b58eee7a6e" or
                    "674ed325d29797b1f1a88c4445a85619017edc67f8b8ad450902b1d352d34d08" or
                    "3bd9c96c76ac9e8d0cd6a9b344614095e9f9d9f1e892c2be2838afd2fe02d72c" or
                    "02c5f9461db657926ff395028916d51908e409fcfe44de76da425fddd8f93671" or
                    "ba7bad91ccfeba4733c70f48c0b5c9315934c97d4ba2ada74fa30bcc50830ea7" or
                    "4d313f35a3862f86406f59853d737375d2628cc902ed2916b8f21b170c941b8e" or
                    "f8bb5534782dd87ddd6d7dba02f60a9ecf2dd76ca529b8e73e094e51d68d0636") &&
                (levelNineteenDataHash is
                    "7733906fe58c39e46e7e3557828fcf433e8e9c1ad147809fb0303fd3a58fb217" or
                    "2a791a0c796442a78b2b93911c04907ecdea793930f517368a3fa8ef098aade2" or
                    "bf9361f20ab16b660c87c39dc981d77c6f3d1105d67835e45b5ac0a97e8b5f21" or
                    "b8fff3dd4cae17928583285b0ee7891afc8e822c32fdabcaa3b41a1c17f2022d" or
                    "ad060f40504a3484c35a90f9a8eb40583ffd2cea7e3a306c4edcf5ad6e00a8a2" or
                    "32358ac1ef81d58f4e485c36fbae164d5376fc50a37e84976c615b9c97b01509" or
                    "f4aba69a4c0ea34bac7e12bf76e18c1c7795b066988aeedad4efd1ec795e0879" or
                    "a0d53709e07483f71fbb30a291b84cc7937769b932a86b94ea5db6f9d905627b" or
                    "8b3c7448c5c8cfe734b8c27cbee4872d5bea5ec5bac72098a1786f8cdb361370" or
                    "ecd3d0f1f888677454d5493f75a4e7f82554018633ee4cc68063bbc5fc7ce25f" or
                    "98e4b085c0ed0c9b166c899faf29b38d7f62b786856cecddf60ad47bd03bd53c" or
                    "19bb391a15db9111d213bd5ae0da1b0a51ac86e2f367c90d91aa47d700371b01" or
                    "55c333591f3ea76126a6cbb22e12edaf2adede78b866a9ea9342c5c3e1415946" or
                    "4c574a631223b29cfc1e65c8062217db6187fc436ef287569ec69d1d0573aa91" or
                    "6c75a7dba991643f274473e5416349a119ff7d8ec0065c76a00c5a3563f05e2b" or
                    "7593d5eaf30658adceba3dfe0ce17ee529aa82cad48dcfc3df9ea7869c402da0" or
                    "3b4a98f61f76667caef13d03513523cc8ceeec480ec136b96277179062429fbe" or
                    "c5f45b9b70839290b5466588df5e28d50756e22952eb6c74ff5b53d66156b263" or
                    "1c58e1709d63f8b7549f07d2f8225b5e1d2183533c3c875373ac875f64362c41" or
                    "a4eec8bd6f5f82dee84eeda8a5dc8ebafd198ef7edd61eacac89811faa6900c2" or
                    "08a4d0c6a8bceb73e879226e2fd5bceb4e0b9efb6ff381217dfd5cd4eb891c64" or
                    "1b02a102284bc8b856e023c366bc81775b2470d2bc5e27b23d9424796aa3eb4a" or
                    "7695e7f3437d24fd61b1d8f2e52a1e3e7e3943bb3b857bc96c0e47cb6d4c4cbd" or
                    "99599c75c3b87f3542f83e410a3e15ad73ad96cfa5885899bd871680d6b9296b" or
                    "1f48a1109791a2e3498cbd4018a3c5e457fcd3f196ead10ef0eb366a826a6a52" or
                    "b6dc9d6ae95ad9f29b995a7e85448bf07d08106642a8bf73d5bdb8c87e74b5ab" or
                    "9dead512eee0125d9c4971b1314b5896658e5c2867b286bf815d2a7abee9918c" or
                    "65dd701cabccd6185e08f63c378d9a0a7b7209c3d7c1f42541c7ac51b4af25eb" or
                    "3b8793744d649ee1907cbc2cc94c976a546e6f4666b21041062d8661e102e988" or
                    "9085142e5c6b79e000dab0c9efd88ed80be05261fa2acdf14e9617a633f2c374" or
                    "c37cd090f927087d06ca9809f46a05aeaf953c661f5bbb5cc350d50261dd3c5b" or
                    "fdee3650cb5554179314b9a21652b0d4965e5ea3551465fde48b28fd97c7909b" or
                    "903effc503419a6cb9ab2005285750a949e33607c953cf9c54af6f9fff33ca84" or
                    "66de1742cca40621bba931e0545b55f5f97ee657b1e3f2d1fd86032e865c0b65" or
                    "a86d16c91353176d0b3520c90325f9cc2662786438de0af122c476c886eeac0d" or
                    "d4b5029f9c75d7793b2a24a5634438de7c9078a5e3cb18b6501e98e6921fa265" or
                    "a42464f8bfa38a15028fa40fcd6e4a9307c01391a648a46e0c4c9a6fc7ac8b50" or
                    "38a32382d7fc5fa6e6c4da742bcc7661ea9ffabbaac4571fe2e6e45d9aab975a" or
                    "7899871364f30038bfb63784da999e11d6cfbd95fb3f06faf9093820384731ce" or
                    "4ce05324c42a9335d2308e99fcd51572563310a3146891b50e3013b4065de8df" or
                    "047b243a197adb94299f6f1a8c8bc727e57fd609b50d259b7662e637142473f7" or
                    "5cc4c6e2a3926d3739c009ec1fee78395d5e9164fa77c430febd21422b558496" or
                    "947bdd86dbac7c80d024e1ec7317c25b3e8fed9a1b683847c79729836f246163" or
                    "09fd45c79f8c813e84d06864c286e4ad89603887a23b14e669748cd15d9a643d" or
                    "0b7224f0bada2beab97e4b9febf45882f232afd57737f47fb41bcac3fc16c08f" or
                    "19f0aab258d799d3b4f9c61a5af7f36e7946648765010714cd49cc7389be13f5" or
                    "1f033d649dbba9f9dcbd1d44cd5c8a74fa1de81f69ed38f09b2fe322b45f844f" or
                    "2b3756fe1e12f625532564f49bf22ac8663e4ff84e901313557782cca958b7a5" or
                    "3774ee8281c455fc977c66e9c740b01d533ddb5d0e9bbb73f0956a0bb7749724" or
                    "37f6b3d294ee3d39a8296adf736fb83fb145e1fce39babf27d0811e8d61a0560" or
                    "3aa87e6d39d5a7eb2c15303a8e0d9ed40818ceb2bd1bd17771d36c6e1980dfa4" or
                    "3c460a8dc8922accaeb76db06d2a27e01214f5b75c05843e9242b9e528bddd88" or
                    "3d8f5a7dfa57d4f016cccbbc185ea79a32eae708e6bb90cc4b87c4466278236c" or
                    "3f608d5f05d5c91e34487eb50ffc306138f030d8b938bd3a865ab5252037faf7" or
                    "3f822a38e69f849022ac7a3a169ff8c95433086dba7345eecb0fc60ed138bb0a" or
                    "44836ffe13e699e854e04c1e04c5d4b7220f900fea04c67b736e1703acf9fb68" or
                    "4f799ae660d6a4c0b8669eeeb90bf314eb051eede95382908db69cca9bbb6562" or
                    "52b38d196601bc0673c48932eddf8412b9b75251a8bf9bca7e8c18009f6dfb53" or
                    "55a703885201ab48e5f5706bbca978459e21fd084a4fe66e9993eda1afab353a" or
                    "57c1b9bdda924c188e218de42d29636856582ca24cdb8cfa1648cf6138dacc6c" or
                    "6038792966e761119981beecb0c7f974c1934b4580efb98bba4e040bc83157a9" or
                    "622881eef1b9aa40bbc75255b69ed18eff23bfce883483ceb0ae6e408368d91e" or
                    "62e42950f3b0dcb63f7b378397f83e60116c117c06586ad36a3ad8cbedb809f1" or
                    "6a84cfeae3cfa8732cfdf2a457f2129deb64ab519b96e0edbfeaf6b89b8055f1" or
                    "6bd305cc0b389843811e29ce3665d074647fde5807abb360b1b9350edaf9a383" or
                    "70746e0722fef3ca08356cde545a7bb07db13824ceb4f24e1aad85ff7a2df310" or
                    "747017f197426df063b6a4992c3a5d99533d213f91cf8abbd60240e5c2ea906c" or
                    "776db39dac7e875c3c8b58428fe99b56de91277b3c130e1ebb39e63c8d639ca1" or
                    "7a71cf455d918f958488cb321ad99e07b30a5bfad344a4d057348182c82e78ef" or
                    "8892391d13a499ed123fdfbd68bd7d93aa7b49ddce7b638e3e86e6c1e9b1cb3c" or
                    "97cf0c192746186b8d55fdf59fe75614871babf7133ed7776061925c649756a2" or
                    "9c31b7de4f8a8e1a351388d3f4632f6d86a9db5719d1335d016d0281be851eea" or
                    "9dba72a6783a46408f35c0ea925878943e15d77317e67f8aab26dc26702c347e" or
                    "a80dd14d18ccbdea944b0e09b0359fe8377ea0bae5088635590abbdaec95b416" or
                    "aa60defa33064f1ec66dcd55f36495b9325ee351b98cd2a58d8ad2aef635c5e9" or
                    "ac3724047032740b06d3c3e0c20965b7c5e186891f9791e3f5837be6c6063c5e" or
                    "b5d61ca86571d65a489371d4299573d688297c3f9a86c239e00f04564a775414" or
                    "b6392ecab115d51dcdebda4bf39ac9f2b98e07830a8988c8a972149624801f2d" or
                    "bdad56fddf4656516fa065a4419849a188cede6e5bc85ba107328fd4df1998bc" or
                    "c0aed4bdf20f292d0dd183bf35e7179f9e1502112ac6bfaa29b4e7cf17022dcc" or
                    "c398cbbc6b82674132ab3b7b773f88a086af55f1e2d3cdeaa0361f7e39957252" or
                    "cc852e97930ccda42da62031c9b6838b62dd4b35c8ed30b240462d95e13ca30c" or
                    "cd76e9eb0cca0bcfdf5072d41ac4cf12f494fc4df28c8daae3fd0ef8a4d85522" or
                    "ce9fe2cc902cd7001300c2bfe3bc4f1b4d3744a4345e11067cb83baad1702dbf" or
                    "d0b4ca373163d90221f796249f09a6ea7b850e3f25a0c3cb29bb6375baccdf7b" or
                    "d724c5d6aab87fcd7dc1adedacd56e2569727e6536a91b1df7e4812746d7fc45" or
                    "d76f147a1a5fa92a2f1421c94e7d5c3931f2a70f3896b0322c2fe1da930d97d3" or
                    "e22e8c903718812d5b3e4e2d5ea33ecc69cbd669c0e8ca2e9d650c5e1f3c50f9" or
                    "e28f3fd39b04123b89ce593ce56e3a8572600bc377aac7eeff3afca9acecab4c" or
                    "e380015cae329482588c12ac1234a9c9813f843ab514a916539dff5f01173523" or
                    "e7741dba915a3de0e286f4d454527da0c5fd6630faff60b7e2e7852b7d88ad95" or
                    "eb393cd9fd7c5a1d18a19a3b6b7dd19c0a68d3ad21834b37023d51a8dc786981" or
                    "ed62f7c51a4c510037f690dee4e027c447733c9d9179684c8ef3edac624b13f7" or
                    "ef87476e9492088c691cbd04df2320d2b5ef96e70e93f0717fa54b92698028d8" or
                    "f035a8193d4c6a5dcd040b0a25fb9db8d146d1560355715d4f1a104b4f0eff72" or
                    "f0819670587523e0058966a8838023c1fbb4d3b3d7000c73c2a418a77c2a4d92" or
                    "f16f157096788f116ee909cea932ef309105e5081e25aa43dbee160b882b484b" or
                    "f47f9b828184817eabb8ed3d0c8dafbb33b28f58e9ecf61d1647ffb96353aba3" or
                    "f593d04816165f33b5428eb338072f18fc20a3817823bc40597387dbf4ea64cb" or
                    "f6f08beadf515218af04ec1c610a01d2af7bffe283368efca39f0e3aaf1d38a0" or
                    "00da0aadeb6288ffd96436c3988b30a8c55f51a01ca02ccb9773463f749f43d4" or
                    "05e47ace29b03ae29eaf5e418006afe1ef933268dd4649ab2128d135aba10123" or
                    "086c3961ffd2e9a0c02be883216afe294992923a6a9d8fdb1a964ce02fcd4006" or
                    "0b15ff5740363dfb2362bbeffc228ae60edd64070125a715d5d54be7e053fc35" or
                    "0ed3f5390e212b47e74c9904822efbdd4ed4079ee5dd73d11bc78625d2159171" or
                    "1087f48198b0d126a954a5b26692cae1d99fdef7c52f6d6bcdf49ef6a0785897" or
                    "11ad2dcf93cc7f07f27f98ba7c9a1a3de9982bfe67d0b8a5422960160267c6bd" or
                    "137f0c54b07fe6575dabf70c49e98663a534ab99e82fb1405b8565e0a7ec015a" or
                    "152cc01390d837bcf688c16a39386dc9be17a9d288916aa5cd2f88dfd02b1831" or
                    "1a531585e3e8b65d7db822d53411e86b99190104c177ad976603dc09c465a515" or
                    "1cb1f33c077e593ca11eb7acdbaeb47e08746e2e1e3e08b2f87be2efe48fcdd9" or
                    "1dac7b56358f4d884ddff222d35108b9c9d339230182d6beb5473cc6a41e080c" or
                    "1e5732155d3bd148469b1468bae40ca44fa62e0bb817a1a3e65f92d4dcf00d7b" or
                    "1f476b02a5ed7e12457f8d2b9e10032cca41c1b3374c746a13b9a973081cea05" or
                    "209f06203ea3a4f9bb6961326ad14af7ccf713ba80bdc326809794d736b60e27" or
                    "291337950174efc0adc15d324886baa87c58c975746a0d9e0d71fb33fe9c5c4a" or
                    "35872f3bc7cb38f2fb208411a7ccedfbff5983c09af0b9bf9b51318c4bf0f6c2" or
                    "3792b846507772fbf1e7d988e31119fd17e5ed8a29b25e567b747585e3f10f95" or
                    "39e2fe29d2bb1c4d4ca05b00382a5d871f8511da891babc32a3d6a688ffc91fb" or
                    "3a75ac8daf3616057ca0dff7da92d32cc1c02cc6c1f2e9a8579a080dcc1b977f" or
                    "3afc03ae0271eda62071d81763c873a663021ebc444c76121cda638ab2f311af" or
                    "3bc64d82bb4cd7c54b09070097fac6fa1de51ec442a20659a7ef1a81dd785a2b" or
                    "40830bb03bbf46d08e78559059c4a6f992a60bfec26b9c065f4875779dbaf462" or
                    "42b87e32965031f8127aab4e3f59323a46ed20d88152b8028030ec0237de2be2" or
                    "43f7532fa25b21f31650e1b95e8dab25d857cbeb9210c52fedba02990605afa8" or
                    "46244e8547eacab9c36d1366fd2afaeee5839120bed17ad7cfc88f3c964b750c" or
                    "4748193284027d5dfd8960a58122779af40b324379a164a009e74ecf79cccaf5" or
                    "4c7d28f28557a2430b7a5ec008efc17010573c83b6164c164967ae3a304f1cd4" or
                    "4cb78893e859c1dedb5621125ad0749d71527d160022fdb4445de4d87a4cedb7" or
                    "4ccdb13229fa8ad71a8f4d5f2d1a13895aabd4506ae712395a5a0c6eb6b8dc12" or
                    "4d13e2f2236abf5f32743eb3d3fd94ade6c66dcddf0bcd813760e7caf14469f5" or
                    "50bf4acb2f1a8ea2e30dff018850e20b0bd1445e38400b81f7e616d352acfe4c" or
                    "5310b54e9603dd6f1a92434968bd69b6e7195a713abbebffcf79c10e60b87b9c" or
                    "54fc50d37955fd34d254b0b0c2311dcfb69e890f493dd2dbfbbe1e6bd77f94b4" or
                    "55914ec9d5dfe7b94d2fed6643ad81ade46de037882d722acc7235bc285bf7ff" or
                    "57ed8d52656ed44a1897b4ee7667f88b120b8f2cbee6b9ee00366a86467b6ed3" or
                    "5a48df3e47a1f82e7db748b8079627a4321d8ff6548b3d8ed5334f30a9ba7b54" or
                    "5a67f56ab3dbf590a2bcd8342fe8501ed18241ad2bf62ab303db93983cabdbf4" or
                    "5b257dba5d0c00b05eebff44a4592f78a4e28e9b0f2f00b0259bf7da9b0c4bd3" or
                    "5b65ea2f0a8f576785de2b893681a362d509796fd03c775642b2d2bf62fd4f3c" or
                    "5b8f9b61668eb21613b6bec8f918d32fdaecbdfe4221a504af84d60f2fa7cb23" or
                    "5b9346400e36718dc71d37faf200bbf1081a19ec311baf3cfa4de1a449b2abb7" or
                    "5bf080d7cbbf0d565db81f633190898dc242e650f93bb639c7f92d605f6962de" or
                    "5c1bab464d34baca33d1044da834ab64a1f0aa8416cc0ceb1ef0ae7007cac322" or
                    "5f616be758317d39c32f5043d8b58b9ba809ac88be8227b4e50a48d95ee865fa" or
                    "63d1878d55fa2cd34bf9e7c3cc2b40eeb45e3e6e220a304d49ed6ce188e373bd" or
                    "648820932df00956385e397229e901dda81517ded2e13ad6db16e88621e06688" or
                    "68f362c0e7605e65ce7f43934ef664f84ae96d445ad6202cc8cd042a821e804b" or
                    "6bb7aa14ade6f1828f7060fdbd2003b1c8c499b404880dd6b0ff11aa279630ea" or
                    "6c46d1380ef87bf933de322630573d330177e5c329ec3573e907ae1979080cc1" or
                    "6c9953c287cf8a389bda2dbe9aa7a2515530e1e44f893c3c2c3b2929010a2ea5" or
                    "71f5c0258196198e58e4798455a07951922991f7237c101158bb95b8e28080be" or
                    "73cdd531e4ab40d3972ebfded0f6ca1a42966e2885505651791e0819c3f572c7" or
                    "77f2a81b0b31ce6ed8022e722c183f953f401014366ad8df371f79faf346470c" or
                    "79f79dfc245db906c51083b950af6c15af9f54c64ee5cf4758fb41d3a2cdeacb" or
                    "7fe898d378420d0c28e7a1e2d216264d2f316811b24c18745501294385cfc303" or
                    "80281f66623f181a3e02da85dd7b21161e8b2bee8de7030e7562485b5c3e03e7" or
                    "8123db05ca7aa569c2e8ddee44942a8994a7ee54a499e1013e77358030a477f7" or
                    "838e11b56945e3e5bfd711214c9e3dc00509caa590723e66d6cc89a8ac86d5e9" or
                    "850fed9c91f5e7910d0bd4aa98ca5643c10c6ac5ccc1cf7e3e6e56f7af12ea49" or
                    "85e1ae8a80871b4a6d0042efc5ccb81838773a676eddba5a5b911ad0721cbc79" or
                    "86cea229d942cbbc8f1f5d648beafc4a3b151f12d7924ed46b937ed091ee6a4f" or
                    "8ba4a6a3f27db8d046af58b37d58276cbdd8cd3df83f39299a1907134bd196f9" or
                    "8e853f4cd4b6a0aaab4a78c7bb92bf7a7e7b74c08c95590b50678b57734c1316" or
                    "938ac491a38ccaecfaba5af68d10170c85ca7caf3efb6b1370ddfb4eba0c7ba3" or
                    "9db3ac7fb9452018f97deb456154689f18aec1f753ade898cb25d0050c2c7a67" or
                    "9e20ede4825a36d5237f5f27d846fc4ccf7d402deed4a0b801a8718fd7533984" or
                    "9e497f31640aff96ddab709b1dbfb3f17b07fb040fba8217554151258dac5265" or
                    "a542c7066be66a49eeb70957e07737bf984b5f89c3b5face516dd92db3fa82fe" or
                    "a593d2b840c433e25b28f92c029023c55b96267f04ce92f85e0b846ead90cc8d" or
                    "a9d46848510a1fb612ed8fd56218044fe0926e55e4afbeb536e01e22fe9817bc" or
                    "aaec2723892d3869752d8b920b4d7c1144180b14fcc9fc1d97acb68a7a38bc5b" or
                    "ac641d43cf7b4b49c7119a74416f1021e39eeb797423324bf4bf43fcd83d6b54" or
                    "addec15a207775e85c3f870aa23853af5dcc09b504a475b49e1fb858822b92c6" or
                    "ae6d67e2e5bb6b21ff3f0b9b206bdf974f64ffb25e7301afbd16a500c5f72d90" or
                    "afde3330c4828a74d82f8cbe3315de65ec181d08f6961b25fe018c93935e0200" or
                    "b8bd1b06b642075d9d18ffe1fbfe57950a340814dca867e15382170e9c7d410f" or
                    "c0a3750374b7d42b96faf37b9fce74dd665d3ceb60542eacaada0805f0cea819" or
                    "c0df7727b1f59ce962b77eeca8902af41e8f6118a76ec9ade74309da54abd30b" or
                    "c3e7dca51442b34af34a189e44c6e2134fe73eddda9b874ea74e7a1eb92c2a9f" or
                    "c40ca8c06c6c640cfb061609f3e117f051d915d3ca940563d1293ac6e40b4533" or
                    "c5e2085c4af8b7834294bb486b855d641aa9376c343f26bb44485a2b752b4f22" or
                    "c72a94407ef142343ad4be049efd7bb074b0e66ec3695166f617d98782de2344" or
                    "c897e074a443944ebfa478a6f0b41abdc2ef45ea25c3f1fc6f3299dd1a67e2f7" or
                    "c9eeb1ee79be4120f4a0a3a9e362f031903bf092450209f6688fe02d99d9f219" or
                    "ceab1422d30545626b4685eb0b5ceef70142c86bf757242ffc3361f39cfb3822" or
                    "d0470c34c3608f910079e477657eab073a433d542a4cf0ed7f2497f15e551f91" or
                    "d351c0512caf000d52f24c0722a9a9041331d60751889728aae9f702221123ba" or
                    "d766fa13e43de6864810fa46b10b96cdfaedeb3c1ef5756d2dd11ccc0c5dda35" or
                    "d925336ac00cf937c1bad73510c74e08dee66bff2ac804320eaf2393f37e0557" or
                    "db3fde3dc78c66f854ae5ff3e56738b07332126889ed6eb873e2ad4c81c6e405" or
                    "dbc2b4e63bc5cff448caafa4a22a56db47533e97cc2eb6e631a806c8372ddc3a" or
                    "dff4772b60af1c8634fedbe03b037a5d734c3b93621d66f1c5e258caf6612e59" or
                    "e22e3741a7dc38d24581fc6f608521a44ec19afa30f7de3292f9fede01f61efe" or
                    "e475d2d51198af1ba5cc1f4adb70763d3ddab98975be8a50ff6bc4a33a18e0fb" or
                    "e7a997b5b1568f712574b87569fcdf9d8dcab798e7b55810c34f00abed34ecee" or
                    "e7c4be43775095939cf3cc6acc22772b4bc9773f4716f163f358fa958f6c74a1" or
                    "eae45f5050f064f0eead2a987aec7e460c5f05f2517c27d461a6025eab4841ac" or
                    "ef08805598ecc7e48202784171b35c121f8bcd5c511b50dcfb4ecf5cf578c9b8" or
                    "ef3344b02503f0be0caf17233e01ff80248cd3254212deec0b3bc3eefd935bf3" or
                    "efb4234ed6e8190d30ec6885bea5c50ba368e0699f0616adedbf0b0b4d3010ad" or
                    "f345fdcaa768ba692747ef614114dd7c7b27504321492631df211be00baefddd" or
                    "f44058b394950ce8e517e238cf025527ce8572b5a8142176b2450bbf718afea8" or
                    "f50078056744a59af6c1e8ae23df0c8de6d349d3c345634099fc8cb349884f87" or
                    "f5750f30e336058275cfa5a36a5178b40413a8e12dcdc8fe8678ee1e3c72b648" or
                    "fb3c190c42ac281f0bfe576429851a512a9df257c77c8c44d2d6483ae3c71977" or
                    "fb6503fab8ec277b87ba80fb91f6b73e71ead17d1714e7eed09a783b0e4800de" or
                    "fbac1db47d438596fae1aeedf60beb4788b2c2d00a35440790337f79b74d39e6" or
                    "02f877218d7dd3c0088140295eecf924614fbc91486aad6efce0b9e3b227421d" or
                    "074f8a7fdf197fe51c47d463a12f2555f48d6d13df930ee5baeb42b8f0bf632c" or
                    "084090e487aa1ef5f5cfd36d4ebaed89941610edd068b962795f5c1ff94a992f" or
                    "091560c4b83720a0cfbca302af9a95f7abd69424ed73d0e637fe8785f7eeff31" or
                    "0a7d335ade902a91389909023dfb17241bea6d7e2af72cb29e14092172ce598a" or
                    "0d19dd832be80aa3e27ad3d0389fa35b29a30b5b656429e8f6bb22c5eb03adf0" or
                    "0f92a9eb9d1554c526674c94f39b1b31a371b6b38d930ada19cd3a7c0142a3e4" or
                    "1014255d501568acdcab620c8164b7a97628d8bdd2b4724051702831f794903c" or
                    "10cdc1a98665606e0c66665e2013102ac36d8c72c3b57ba76cf5ae7330b4898a" or
                    "12c96bf4ad59fc53b8c8a9e98c19a3c1a2224c74201f42d34f6a9a607c8c9da0" or
                    "133d57859dc7b1dd9c47565cde8c77d0b8e74139e8abbc7c248b8c381c9a47b7" or
                    "15f9a76fc9cf47d199abe04c3509dd2a894c5d377498c457a4d5ea91e20a3f9b" or
                    "165561882ae30ced1b01045538eb009fbc5a3a6a71dec9aab1e0bff200e13a8f" or
                    "16683b37d3c475cc9f2867480edaf120e85809545ded15a2498667b80b51ed12" or
                    "1746d5886dff2723459f049a015f59658de2bd14c0ca3ff8d875a9187e4beab5" or
                    "182165dcbc6f6dcd48c66998ecfb250c2ff7003cd6235f6b5076f6507f9e1558" or
                    "1945a07a74f60c8fe6595dca1e68bc117a472cc8fe95f3b58ac4897687d20bfc" or
                    "1bf04f74a072e98483d2431f2b2a9343f8244772bd7796bdf2343be536a438f6" or
                    "1e331971cb9a6e1d92f0ff40d323a544ec73a7baec2f9388969126d3dce4371b" or
                    "1e5f2442d802163d05dd8720a66229cbacebb85a6e3e23a88aa6074541802ba1" or
                    "1e9f0cf1e111879ff2f90ca211ef61225112c97fc19948aec3c679e08fe05de4" or
                    "1fa5ffadd30ab67ed00f110a07fea80dd65599a69030b590e33848e09b1073be" or
                    "22006115d0b14971b698d9d795ddd8bd1229a3e4eaa502ca2e7a183e1efcf0fc" or
                    "24228e2d6698e8cf650f1a8ebfbc7ec80f686492bddba7d87c0958098ba6b60a" or
                    "273cca4a49c84036b9dc34a355f899b98ab219314a60428ec4801c7d7d284e1c" or
                    "28ae71fc82ee18ef0ac96faf85e9e8d4820e519e09b41f550c3401b574ec42c8" or
                    "2959512566e0fcd7d58de3d298c3169f2ba0edbd9c9e31944ac1db52e84b4091" or
                    "29803addeead471e7c2e842bc890119fb974f61dfbe143bac1113045798ccda3" or
                    "29b5aae0a051aaab9b90c004f478c15d4f4a0c67d7e46e76cfc5529fc48a2d81" or
                    "2b56912866d4c3e84cdf6409a28450458e5d5d25ce0c0e5f2ebd602cadc6b6d4" or
                    "2d1e69d01ae57c1d9fa47cf3a197a49213fe5ff3646bbe4608c6df4a300afe07" or
                    "2d223628e2c93f61424d1520de2c8632a74fd83663cb058ed5874ecaff772c31" or
                    "2d535ddb7749bc24b46995f1c375bdc66aebb15011654e517bf6a0b2fa760dc0" or
                    "3204e0f37fad9f7f441b43ba6996896a5dc0838ba6ad9982cef58952655913c4" or
                    "323230c62f64c9dd66eae2bea9466d76cec83e82835e0dfe05bbba7d24892e0f" or
                    "3360eb23ec72050952acaa437f141ab4348380f06fe7a4d773615caa8c2afc8c" or
                    "35f8fdfb8da248e15033d7d7cd320a8fb562ee988105403b271778585efa9c34" or
                    "37319c8075d5448790e808e7740bce351c291290d29a26050fb917663441e07e" or
                    "397f1259b8ee839a9cfdd0440cbb32fd3a4a892af38099eca72c2cf9a61ca353" or
                    "3ade691cf7dabc74e6f36d16c24164ce8f1fe8aa97b2596fb9593fe87f02942c" or
                    "3ae553ee4a224c38caf48a38784920d13a21d1fc1320551d533a05b8e754ffe9" or
                    "3c01452eb0d1a8a710d341dfc9265b1bf38ee98e90ca652da462afb0d0c26a31" or
                    "3ee15edad6278ebd6d41bcf8b98b339e457300bfb5aa2dfc4b0401d18a48bf5c" or
                    "439552170dca3fac945e2616c6bf4c2bc74ae37c6e4651ead7d6b6e936218597" or
                    "43cd24c2bdcde2a8f0167ceadb84262a1b7b5af3383fa77e68689b19ccfeb8de" or
                    "464bc17ae4ad567190d8dc4311600bb5fef06d21f74448a16b9e58e1365d013d" or
                    "47163c4d09f4d52d6afca89f32d1e186618be8d18fe0b74e8be17e6fabf354dd" or
                    "4cde60557c41c428578962fa27ba40a8c0bdf4516df971adabe62f56c67aaeab" or
                    "4d4584fc026a194c0cfd35eb9e94ec235ba902941f1617b5f1b4f1486a05465d" or
                    "4de6e612829bf8458516d71fb2b690a1d5e9913f159c6fe2edf82f84bfdc5a98" or
                    "4ef8a2c00812ca6ced1019a98ae95f1f71883f65004fd907bac81e163122f502" or
                    "4f02189860237614c9bf503a9976d807e969676c62a682b4031f338ae9094bc3" or
                    "5162cb18515416f4863047c7c057568ccbbc1a4652f53a5cc467b2f994ca18da" or
                    "5546448acf0174251089070698e12e60ba5bf0a64fa2b556505e4d54902523d8" or
                    "55c3f0b542cd719dc07cf91b315f787aca975cb9820ea822cea9fdf448bfb765" or
                    "55f0df3c33680b448e360a3c6e8f188f7e41007eef0d863de66c549267305d01" or
                    "561f78150a121aa0086f639d2bdcf373c2b37a153ced71ce5dcec3dc1f071e84" or
                    "57005e9333d903eeafc657949b102015ab48140076de951ae5660d03cf1a66ad" or
                    "575e78bce298dae44e9435b40a9bd322e5a9304dae3778eac25055d2c442b0e3" or
                    "58885f2d33e3de3d27a01ce65ed6e669f1d90a5ed35d3fbfb1798e349eebb6ab" or
                    "5bbd334d6ea9c3aa68e5b8e9975a3813c2d34f3658cb3b71756d50d3dfe8fbf2" or
                    "5c7fa72826f6bbf03b8e2ef687b7f8f11e91389a6e90b4049618c713f291b757" or
                    "5f415abb8267c8510015692f6ff42332561e7940738cac700be3d5fbefa3b158" or
                    "6004c605948dafeb7f4e187eea6fd8005a7db40096603f162163dd6143ba928e" or
                    "633d36b5aef7ebbf9dd493ac68b620ef258796bf344d34fbb28ae152e8576c0b" or
                    "65262c8da5180668cfe13009d9ceaf04d430855bf49f70306146d7ed9e4684c8" or
                    "66c8d1448b4b0cf69a55e5c316a8e7cf30a8e6ccb74be4a654c58592a93b9313" or
                    "66e6968a911f3b3e67d5e0e8458626337fd8817b6b1921ce77fdab55984ec02e" or
                    "6801576fb029bd600ebb64dcf986108500d1f62b0dd9a190b14dfeda3b9e290b" or
                    "6a11d6768411d04bc1373e1e117ad269c06dc3744de1b9cca196387062349125" or
                    "6fccae289157f326b04c9c2859c0ad7ed32b49391aa20ef41c86d50f98aa0ca7" or
                    "7125709e33d453e1e4ee82ecfe8a2aaa44544074153ee6983229ae24f5025a14" or
                    "71b4b9ff524fcae56ddbe6f2851849bc3a79f64f240dfb90ac316d3d376400e4" or
                    "7209538debb903a1480b3877c3da97e25e60add78bc1fb4014b49ea20cb7fcca" or
                    "723ee3175b850edb48454cdc0c3c58ee2ad783694b607fe75f521864ef63bdff" or
                    "737b94eaad7e1cd72289c0218d435631bf3422f2f2c97f38bc6d42add9b396f6" or
                    "73a8a53b366a4fb3e145b22da7c28524aa4a3ec3c22d20f0535dfef3d36e0808" or
                    "750ecfdf5ad15eaa637ff1e27f2e7e96856e76bebd25a6648adb91b31750e172" or
                    "76b43f250f8d14411c6250edd7cb720028e17949f1cf84af492d94c504ac588c" or
                    "76ed60ee8957f0bb7ba4a9356e195e260e5bf310e8a34ab5d128c7374994f1e3" or
                    "7a67d53785bc80252f30abca48266d637f2e7fbc533a840175bbd33bdb03c7d0" or
                    "7a8d64c8642b82d94446298e685eed19cb9f99df80e1d94a72f5b7847c2c731f" or
                    "7b1177546e17b239551c3f856a0a5c4825b4c3f93a91f79214bee6fb363d8cb4" or
                    "7b715567d7f62ee3043cbcc16134cba58f3c5eb1120ccaacdb17817e73febd43" or
                    "7dd522101c30fe1eddc36e5ed32a1e5bfaa01c84100d409a1312a7c3b20b87fa" or
                    "80f11282f7672d8217647786b2490c3100a3bdf40e5dfff3662cd0bc0e4db779" or
                    "814f43b9f4d61c8b46247bda734c1acd1cf2d28a3780aad91069f35cb12cab6a" or
                    "81cc00c85e4cffd3c578db3bd666077a8bf0f5607307590055e48de44c43b1f5" or
                    "837382dc4e0be7e83e995627ae2b7c86a7ac9461b3d68b3bc11f61525273f058" or
                    "84601a2e7321c4debe50d63793ec17a578f0bab43ad5240ffa9ebca2da750f0c" or
                    "855f6fcdafc01b05b15bacce2936178b21aa70cf2b0ae34dae011dcef76153d0" or
                    "85a0cc86403b5aa131c89869f22a436b84bbe549bd82f25a1aa2ac4fa657aa73" or
                    "866e9189c10ee2ce558a105265b7bebf262796554a03f6292d95a342ed01a31b" or
                    "86bc4200b284e30a0fbe5363cefa9998207cbe05d10c4499c5200a587cd6d18d" or
                    "86dc3fb4926ad0c05a6aa1dd835cce0a20bf3f4a3ceeb7fc0586ac2651350236" or
                    "8af95d6629549189b78f334880e9bb6d59e47eaed6f1554ade01d9d7b514e0dc" or
                    "8bd390e5178608823840f51015a1594bd963ae80e834c1a0efe44d932940ed16" or
                    "8dcb4bda8f8cb30414fbe15d3c24bc55bce734367a8f613e388fdc01ecc32f20" or
                    "8e842f8e24c25e26ff58103ce6926366a7eff8dd3bb01c88f91a1fa4819081a5" or
                    "8ec6d02f79cf032187455ef2c3b51b8887fbb8eb700fa91a0417a398fa996cf9" or
                    "8f44d3c3e8a622cc184994a6bb5c3135888e5db98d1cac8d37e42d329167170a" or
                    "902dc9fffc2df923f4f8c3886ce442d91a1263c14b0b48bbdced8cc84fe37808" or
                    "90cd674a58c8c2300ec3b276fcd60eb4aad97efa1ebaf214870e52c1f8a3e746" or
                    "918b0371968c9d5a71839970c7ecfd7df85b70ffc9043884337ab58b539b3f26" or
                    "9267cb31caba15c473295f475e773667ec3c86875875b6f2692cbac3fcd85da9" or
                    "92d7c18f1c2ff55d21cb029123fa20154f57d0eda92b6a5eb1424592d865f19e" or
                    "97e1ceb382480763ea2c10c8235e4d8f657d79312e7258779693980943d55e43" or
                    "99187c345e03bf1050e8a1c977b9bae7de10386b49c4eb1f5831a7bda2265a9f" or
                    "9bd9ab2b15fa608518b923dcf39bba43d7566f24ec5d2aa84693230f3b78ab16" or
                    "9c3097d615160aec5c4ee1b086e576c98719bdb531b0afbd73c73dc82b1a6af9" or
                    "9c3e0be2a35c74e2412b44a3cc137e83b0f8049d6fb24ffc51e0d1ab2eb72f40" or
                    "a2e1cd35e368d1223279c09f7ad378376dbed3a26fb355125069c06894a282a4" or
                    "a2e8e99b75bc085cc9b43602fa9802c82917a4d24d0fa1de1d05808fb35039bb" or
                    "a3ccc633bf90d588add77303af0a46a32f35027387a472de37037fb8aeccf96a" or
                    "a3e8a5f0ce32cb8ca74eab959aef3b01f1ab65e7e536c053fcdb398b1606189d" or
                    "a405de50eea7087cd7a1c7c15b4505dda2bf2134e5259d98585b55e5456a7137" or
                    "a51c2bfe793f0f95535c75d99cb39f9f001007f634682df2bca9a1fae489b0fd" or
                    "a6d95ad5401df35fa8f83290bd8f2908624a2f2fae2f0704ea7a68f0b1e13dce" or
                    "a946eaf0d27aa951d3af35bd1741206d0192437e03545181d6d8adfa1a30833e" or
                    "addfd947f61afbada965f56fe73309bb93d1b5330448139d1f213752c7d01817" or
                    "ae2803ee8d86136e4d59e733656a88776b89020bb69ac9aaecaba5b70cfc663c" or
                    "ae6dc431bf6c4c4f5f5f6aa1ee5ea64fbd9d9573010249e71c62437549a7823e" or
                    "af44dc1ec9cf9442af268362cd853bb6980b53a55e67fe4f7f251e2574fee8d8" or
                    "b037b3468e74ae86ca5f64f58e6825164d656a3586bc6388ba9217b49d69f8e6" or
                    "b139b8729e20e4ae4dd92865a7f650583ae1f333e0930e6deea89dd30c8ac8d1" or
                    "b19d4a4ef9293d5665b9a69b653f435da11983dd21e962ea2f6af719ea053425" or
                    "b2669a24e7c49c8f08076870042216f673fff7c43dcf1a9e88e5e3a74ba7575f" or
                    "b2e30d528aea7cd6f434da45eee20db571979304ad71c63212e323426ee54b73" or
                    "b3bb10585d623f81504c9de0cf53cb061cdbea0b22c875bc1e30d2b364b66819" or
                    "b3ceb03f33e462bd992ad2cfffbb4514bdd08acc027a6bd71ef811bebccd1cd8" or
                    "b663ed2f25e14ee0bb3d6c6d2d0b4d1ef268ad68c3e6b61b4b6db4cbd9bb7f82" or
                    "b934039d3bfefb5b023458b99546fe7122f17dcbee033bd5744376924c43aa82" or
                    "b99a882c03c92c9a535da446b33bade2d6fd7186dbac872f5352695f82e819a8" or
                    "ba5c00ea36055276463518840b3601e334812c3e5818fa272358c6261e0dd1a7" or
                    "ba9e1ae82101c956e091533cbe415c5c7c2f55200200112e8188d94826fbed50" or
                    "baae12c6f5c65cc1434effae6e23b0c3a326a629571d0e579fbc71b93fa6207f" or
                    "bb0bf3ce8d6378aea6253ad03fc0379fe49b5ea6debae62df9a57ec55b155f16" or
                    "bbf250e9ca32a41d67371688b577dc45193fb23ed570f877ad346441938a7565" or
                    "bd126ad150f03501e67c8ec5baa8160dba93627c8b746fbf3ca499e1ab6eff80" or
                    "c09aaaa8a4d2a4c7bb20e885cbab6a43ff8ec26c61926a002f59d41302f49713" or
                    "c1b49b770e4f45aee05632e1e1fc43166ec75bbd49847790b1efd35723055ef5" or
                    "c2acab489c0a5639bdba36dc2fac33a154cfccd903b32908e68b1fd15583a3e8" or
                    "c36b1e750201b362c0312c2d85eb8474bc5447323ffc3b8682fb0b5fd9db73f2" or
                    "c60f186313297fc491ae165ff6cb22805a90896daaf7127aee82739485b96528" or
                    "c65e74d4db6ec88429da1451b980b50c699316c88c4b2db58ea568c999ef941d" or
                    "c7092e8aaa2273d936c6cd531d8cde6cd096a3c42da8d71dffb94869f2b5a3fe" or
                    "c8a94930ab1d79e5ee74f57280527353333f654bc575a7d58b739bf8566e7811" or
                    "c907b23a593de64d6ce9cb97c6b8545b25cac91082d6662350fd88b00847747a" or
                    "c9e7c936d8def827c4a50f5ad57b24dd31045032d93efba7e88c3ca334904ae8" or
                    "cbefa33109f5349fe5c3b90e6b5db09cb7ee46322c9fbf5cb1b227c8b1a06f84" or
                    "cd7383c9f1a69429dfa13dcd2e6c5f8f0675c7e0ec61f33bff13f2283ae25847" or
                    "cf1f74c3694aff7435e4a4571e006f6841344551cf7269f1ce3f5123178d95bc" or
                    "d0c6cf7ca2e6e90f2cee92e4fabec813d8550a8fa9639fe5926589078562c249" or
                    "d1fe6569a17406bc9182a2975555df181f43f8dfbee9bf11f86641dc5f82f09c" or
                    "d79115a8c887e5682a2a0988d2ecd092964746fdd7647dd02ccb539990a66a70" or
                    "d81b89add8b9c7c57982b086310de4a8437aef3eec70f05feebb53c3af82d580" or
                    "d9528caa6007f98ea765349aa8cb15af38fb2e8899ae0295ab735c329c68e010" or
                    "d9bfa292df89e6b81af7191e64ce1412fe609eb780992858ae3ce7b59836fc99" or
                    "d9c0517f22ef3763971569111ffea8bf8affe654a554a843695abc86fd45a4c8" or
                    "da235f4558480a6ab174a913f517dcfd9735db7ec76fd0d32d7427424835a609" or
                    "dbc5f396abc10e28512106b80d1dee76b98ed23c666c65dd7b30b03602a352fb" or
                    "dca1cf0dea1fd9ca6bc9dcbb310804e050447d126d1bd60ce38c760dba1533d7" or
                    "dddfc29503a837e21a27a48393be4fb6b05f0821db8720890b2eab36dc2d9f0e" or
                    "decd584ccea3221249f6908a38cdcf1daaf156427fab418644e9818f40cd5b5a" or
                    "df876271e5c28347194820f4cd7c6f4f60133e9a4451d3b099ccb934063cf653" or
                    "e1b13d0e9249e6b6a4f9f9a06feb3929d133d2218b7149de963fdec3e110d51c" or
                    "e2098bb3ca31a6f647ced58bc1ef0fcfd79284018dac36b5f91478e1083fa40f" or
                    "e24a0a4a652268b920d458fff314d32f9bfcf52ed44b2d4a13b6577cf6bc6289" or
                    "e280e6da3c53654d2e33e2d34c4306ff43525a3eeadb8702add99be5d8addae7" or
                    "e34f5242ac16289dfc8e51317b73cc104561926d42dd0e43883fae6aaf6dde48" or
                    "e3747d6fb337b6787d2800eaf0d3e6aea475767fc899efb2282f22595e293308" or
                    "e45f1ad60c848404a1fc7d2242449fbd3aa41661bcff1797eb9a6e55528bb319" or
                    "e467931a55c3b06e39e01a82e030fc718fcc6de67b1067a0e88126ace35f9b50" or
                    "e486de02d5b0a212cec5e59016a2e1761bd0a1eb643c1fe944e0f358b4b9e067" or
                    "e6c8aa499a60a2db08219c655b3c0ca2d214933dd32380bb74419274c6ad98cb" or
                    "e7377cfed8c636b67709848629840190f196daea8ccc7f534e85601d871482f9" or
                    "e7cf7c839efcfd3b413ccc35cdf36711399b94d52ade73abc5ea69d418068a7d" or
                    "e9a25a61b91abf85ce5ba911ffabcb5d50d6f032e389004d4700a4d4c4f7e91a" or
                    "ebf7d8f12d156d92fcf9f27ef187d3a22c0c417965386eb4166ae2b92d61b31f" or
                    "eec9d71048c5f34ed1b5717ef7a7149a274802956537b8383032296458e94340" or
                    "f08eeb2fd59ded94fc78254bc54e387ddd952ab1a292dad04f8d8fdcefd1e4c5" or
                    "f1e3a3348a30503009a14e7d66d30c2858e890d5660dc357a874050a0bc01355" or
                    "f2b9918dc89aaba719d9d8001fef5907b786349aba63fa3784afe714c181cdcb" or
                    "f36451132237ea085368c8b9acf504237d8ba175dc6040cb101262b8754a19dc" or
                    "f4ff0c998dbc12c922e671ab15264ebd589b8a7623ca5beb233f00186b5c35c8" or
                    "f556781b7a6f51ac6db3311857ad115b0d314b264adcce9409bcaec26d575ee3" or
                    "f9b27d9194d0a1fbbd770200fa58ff8cf087c3e8fff741a6ab7069ec96dc64f9" or
                    "fa4b394c4cd1c11cf3bf2b3d7db7588288fe6ce2a761dd52d2f652f687cfc0f5" or
                    "fa736734fa0a97bd8c965f59142f8895f0c6e1f9a3e4bf111179457de9e33bea" or
                    "fbdc143755ca6650bdb25d399f50a03f9acfca7d19a7e913f23ba44c9e031606" or
                    "fdb30189c47c1c1a9aca93c07a9c0f66b5915580a3936b45bb60ab20be069ba1" or
                    "fdcdfcc75a75d60f23fd1d0e83b8f3305f7eb53ba0079376f0d3dcf60bfd7fea" or
                    "fe6ec18349fd9929ae43b613df4237f4dc0f8f3ea910e74e8953462bcb5811d1" ))
                return MoveGeneratedDungeonFloor(action, capturedLevelNineteenFirstMove: true);
            if (currentLevel == 13 && action is >= 1 and <= 8)
            {
                string input = Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0, 0x6000))) + ":" + HashWorldHeap(world);
                if (capturedLevelThirteenSearchStairApproachInput == input)
                {
                    capturedLevelThirteenSearchStairApproachInput = null;
                    EpisodeTwoMoveResult result = MoveGeneratedDungeonFloor(action);
                    if (action == 1 && result.Moved)
                        capturedLevelThirteenSearchStairNorthFollowupInput =
                            Convert.ToHexStringLower(SHA256.HashData(world.Player.Data.AsSpan(0, 0x6000))) + ":" + HashWorldHeap(world);
                    return result;
                }
                if (capturedLevelThirteenSearchStairNorthFollowupInput == input)
                {
                    capturedLevelThirteenSearchStairNorthFollowupInput = null;
                    EpisodeTwoMoveResult result = MoveGeneratedDungeonFloor(action);
                    if (action == 1 && result.Moved)
                    {
                        capturedLevelThirteenNorthRouteStepsRemaining = 3;
                        capturedLevelThirteenSearchNorthRouteInput =
                            Convert.ToHexStringLower(SHA256.HashData(world.Player.Data.AsSpan(0, 0x6000))) + ":" + HashWorldHeap(world);
                    }
                    return result;
                }
                if (capturedLevelThirteenSearchNorthRouteInput == input)
                {
                    if (action != 1)
                        throw new NotSupportedException("C2 level-thirteen stair approach is recovered only along the captured north corridor.");
                    capturedLevelThirteenSearchNorthRouteInput = null;
                    EpisodeTwoMoveResult result = MoveGeneratedDungeonFloor(action);
                    if (result.Moved && --capturedLevelThirteenNorthRouteStepsRemaining > 0)
                        capturedLevelThirteenSearchNorthRouteInput =
                            Convert.ToHexStringLower(SHA256.HashData(world.Player.Data.AsSpan(0, 0x6000))) + ":" + HashWorldHeap(world);
                    return result;
                }
                if (capturedLevelThirteenSearchFinalFollowupInput == input)
                {
                    capturedLevelThirteenSearchFinalFollowupInput = null;
                    bool stairRoute = capturedLevelThirteenSearchNorthEastPrefix && action == 2;
                    capturedLevelThirteenSearchNorthEastPrefix = false;
                    EpisodeTwoMoveResult result = MoveGeneratedDungeonFloor(action);
                    if (stairRoute && result.Moved)
                        capturedLevelThirteenSearchStairApproachInput =
                            Convert.ToHexStringLower(SHA256.HashData(world.Player.Data.AsSpan(0, 0x6000))) + ":" + HashWorldHeap(world);
                    return result;
                }
                if (capturedLevelThirteenSearchEndpointFollowupInput == input)
                {
                    capturedLevelThirteenSearchEndpointFollowupInput = null;
                    EpisodeTwoMoveResult result = MoveGeneratedDungeonFloor(action);
                    if (result.Moved)
                    {
                        capturedLevelThirteenSearchNorthEastPrefix = capturedLevelThirteenSearchNorthEastPrefix && action == 2;
                        capturedLevelThirteenSearchFinalFollowupInput =
                            Convert.ToHexStringLower(SHA256.HashData(world.Player.Data.AsSpan(0, 0x6000))) + ":" + HashWorldHeap(world);
                    }
                    return result;
                }
                if (capturedLevelThirteenSearchMoveInput == input)
                {
                    if (capturedLevelThirteenSearchSouthOnly && action != 5)
                        throw new NotSupportedException("C2 level-thirteen Search route is recovered only for the captured south continuation through this corridor.");
                    bool endpointAction = capturedLevelThirteenSearchSouthFollowupsRemaining == 0;
                    capturedLevelThirteenSearchMoveInput = null;
                    EpisodeTwoMoveResult result = MoveGeneratedDungeonFloor(action);
                    if (action == 5 && result.Moved && capturedLevelThirteenSearchSouthFollowupsRemaining > 0)
                    {
                        capturedLevelThirteenSearchSouthFollowupsRemaining--;
                        capturedLevelThirteenSearchMoveInput =
                            Convert.ToHexStringLower(SHA256.HashData(world.Player.Data.AsSpan(0, 0x6000))) + ":" + HashWorldHeap(world);
                        capturedLevelThirteenSearchSouthOnly = world.Player.Data[0x4e22] is >= 34 and < 40;
                    }
                    if (endpointAction && result.Moved)
                    {
                        capturedLevelThirteenSearchNorthEastPrefix = action == 2;
                        capturedLevelThirteenSearchEndpointFollowupInput =
                            Convert.ToHexStringLower(SHA256.HashData(world.Player.Data.AsSpan(0, 0x6000))) + ":" + HashWorldHeap(world);
                    }
                    return result;
                }
                if (capturedLevelThirteenSeventhMoveDataSha256 is not null &&
                    input == capturedLevelThirteenSeventhMoveDataSha256 + ":" + capturedLevelThirteenSeventhMoveHeapSha256)
                {
                    capturedLevelThirteenSeventhMoveDataSha256 = null;
                    capturedLevelThirteenSeventhMoveHeapSha256 = null;
                    return MoveGeneratedDungeonFloor(action);
                }
                if (capturedLevelThirteenSixthMoveDataSha256 is not null &&
                    input == capturedLevelThirteenSixthMoveDataSha256 + ":" + capturedLevelThirteenSixthMoveHeapSha256)
                {
                    capturedLevelThirteenSixthMoveDataSha256 = null;
                    capturedLevelThirteenSixthMoveHeapSha256 = null;
                    EpisodeTwoMoveResult result = MoveGeneratedDungeonFloor(action);
                    if (result.Moved)
                    {
                        capturedLevelThirteenSeventhMoveDataSha256 = Convert.ToHexStringLower(
                            SHA256.HashData(world.Player.Data.AsSpan(0, 0x6000)));
                        capturedLevelThirteenSeventhMoveHeapSha256 = HashWorldHeap(world);
                    }
                    return result;
                }
                if (capturedLevelThirteenFifthMoveDataSha256 is not null &&
                    input == capturedLevelThirteenFifthMoveDataSha256 + ":" + capturedLevelThirteenFifthMoveHeapSha256)
                {
                    capturedLevelThirteenFifthMoveDataSha256 = null;
                    capturedLevelThirteenFifthMoveHeapSha256 = null;
                    EpisodeTwoMoveResult result = MoveGeneratedDungeonFloor(action);
                    if (result.Moved)
                    {
                        capturedLevelThirteenSixthMoveDataSha256 = Convert.ToHexStringLower(
                            SHA256.HashData(world.Player.Data.AsSpan(0, 0x6000)));
                        capturedLevelThirteenSixthMoveHeapSha256 = HashWorldHeap(world);
                    }
                    return result;
                }
                if (input == CapturedLevelThirteenFirstMoveInput && generatedFloorNextHandle == 0x67b6 ||
                    generatedFloorNextHandle == 0x67b8 &&
                    (CapturedLevelThirteenSecondMoveInputs.Contains(input, StringComparer.Ordinal) ||
                     CapturedLevelThirteenThirdMoveInputs.Contains(input, StringComparer.Ordinal) ||
                     input == CapturedLevelThirteenFourthMoveInput ||
                     action == 5 && input == CapturedLevelThirteenSlowTrapInput) ||
                    generatedFloorNextHandle == 0x67ba && action == 1 && input == CapturedLevelThirteenSlowTrapFollowupInput)
                {
                    EpisodeTwoMoveResult result = MoveGeneratedDungeonFloor(action);
                    if (result.Moved && input == CapturedLevelThirteenFourthMoveInput)
                    {
                        capturedLevelThirteenFifthMoveDataSha256 = Convert.ToHexStringLower(
                            SHA256.HashData(world.Player.Data.AsSpan(0, 0x6000)));
                        capturedLevelThirteenFifthMoveHeapSha256 = HashWorldHeap(world);
                    }
                    return result;
                }
                throw new NotSupportedException("C2 level-thirteen movement is recovered only for the captured first and second action branches from the stair-entry state.");
            }
            if (currentLevel == 12 && action is >= 1 and <= 8)
            {
                int routeStep = Array.IndexOf(CapturedLevelTwelveRouteStates,
                    Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0, 0x6000))) + ":" + HashWorldHeap(world));
                if (routeStep is >= 0 and < 39 && action == CapturedLevelTwelveRouteActions[routeStep])
                {
                    capturedLevelTwelveRouteTurn = true;
                    try { return MoveGeneratedDungeonFloor(action); }
                    finally { capturedLevelTwelveRouteTurn = false; }
                }
                if (capturedLevelTwelveFirstMove && IsCapturedLevelTwelveFirstMoveSource() && action == 1)
                {
                    capturedLevelTwelveFirstMoveTurn = true;
                    try
                    {
                        EpisodeTwoMoveResult result = MoveGeneratedDungeonFloor(action);
                        capturedLevelTwelveSecondMove = IsCapturedLevelTwelveSecondMoveSource();
                        return result;
                    }
                    finally
                    {
                        capturedLevelTwelveFirstMoveTurn = false;
                        capturedLevelTwelveFirstMove = false;
                    }
                }
                if (capturedLevelTwelveSecondMove && IsCapturedLevelTwelveSecondMoveSource() && action == 2)
                {
                    capturedLevelTwelveSecondMoveTurn = true;
                    try
                    {
                        EpisodeTwoMoveResult result = MoveGeneratedDungeonFloor(action);
                        capturedLevelTwelveThirdMove = IsCapturedLevelTwelveThirdMoveSource();
                        return result;
                    }
                    finally
                    {
                        capturedLevelTwelveSecondMoveTurn = false;
                        capturedLevelTwelveSecondMove = false;
                    }
                }
                if (capturedLevelTwelveThirdMove && IsCapturedLevelTwelveThirdMoveSource() && action == 1)
                {
                    capturedLevelTwelveThirdMoveTurn = true;
                    try
                    {
                        EpisodeTwoMoveResult result = MoveGeneratedDungeonFloor(action);
                        capturedLevelTwelveFourthMove = IsCapturedLevelTwelveFourthMoveSource();
                        return result;
                    }
                    finally
                    {
                        capturedLevelTwelveThirdMoveTurn = false;
                        capturedLevelTwelveThirdMove = false;
                    }
                }
                if (capturedLevelTwelveFourthMove && IsCapturedLevelTwelveFourthMoveSource() && action == 1)
                {
                    capturedLevelTwelveFourthMoveTurn = true;
                    try { return MoveGeneratedDungeonFloor(action); }
                    finally
                    {
                        capturedLevelTwelveFourthMoveTurn = false;
                        capturedLevelTwelveFourthMove = false;
                    }
                }
                throw new NotSupportedException("C2 level-twelve movement is recovered only for the captured north/east/north/north action sequence.");
            }
            if (currentLevel == 12 && action == 10 && Array.IndexOf(CapturedLevelTwelveRouteStates,
                    Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0, 0x6000))) + ":" + HashWorldHeap(world)) == 39)
                return MoveGeneratedDungeonStair(action);
            if (currentLevel == 19 && action == 10 &&
                Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0, 0x6000))) ==
                    "a1e8b66d562415597f565f8207fc103e7116474cce0df7247e7871064ef891a6" &&
                HashWorldHeap(world) == "983cf8ea510e09c2615a92c842c2f222e02da158b5bf8c8c98c330cc72a585d2" &&
                generatedFloorNextHandle == 0x6d68)
                return MoveGeneratedDungeonStair(action);
            if (currentLevel is >= 3 and <= 5 || currentLevel is 6 or 7 && action is 9 or 10 ||
                currentLevel == 8 && capturedLevelEightFloor && action is 9 or 10 ||
                currentLevel == 9 && capturedLevelNineFloor && action is 9 or 10 ||
                currentLevel == 8 && capturedLevelEightFloor && action is >= 1 and <= 8 ||
                currentLevel == 8 && capturedLevelEightFloor && action == 42 ||
                currentLevel == 6 && (capturedLevelSixFloor || capturedLevelSixFreshEntry) && action is >= 1 and <= 8 ||
                currentLevel == 7 && capturedLevelSevenFloor && action is >= 1 and <= 8)
                return MoveGeneratedDungeonFloor(action);
            if (currentLevel == 7 && capturedLevelSevenFloor && action == 42)
            {
                string input = Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0, 0x6000))) + ":" + HashWorldHeap(world);
                if (input is not ("4fc88755990fdbb0ec5524ebc212d8cf5195607b9cfd9129f774a2be025a5a2b:6af57ad116a3d56cb0c2c401f3cabd0a1d7b5e85d02c9809e4fd532350ab805e" or
                    "4e71af62a67427a745d799b77f0b49d090c7430bd155a8c17d2db8d9a3e4c0cd:bb7016cf810f705f0545e07a4439d6045be3c9aaaef3037c3968962a50bae01e" or
                    "ad1db749d661f9520166a95257592b870cc18386207c0d260c955bd8263038f3:5c0a67faf68b2cf2107187a8ed47d67cc5a658b3c25130c166566b987baafe33" or
                    "5ce7aa44dbf7b98ca9a9b2346e76fb4ff98669af6e5ee0e647197c4d90c14bac:7f74b7148108721981d4a6d23fe81eeed1f6395fd2181eb6496097b1bf43292e" or
                    "72f536ae9d21aab6240e95a432f4f044bb2cccabec8034958ead583f51cba350:8f0ee62b5538b266396a80a41d2a0bce9218dcb185b763c3a6bcd375c65bc7a8" or
                    "85c2676c1da5ea12e9f391daeef689beaa92305cb89b9ba6a3139813c3866920:aeda3593470286fdbe6c161aa1a28e08519d4ff7b3b1faa7a8e0c53db1641601"))
                    throw new NotSupportedException("C2 level-seven Search is recovered only from six captured native source states.");
                return SearchGeneratedDungeonFloor();
            }
            if (Word(data, 0x0096) == 2 && action == 42) return SearchGeneratedDungeonFloor();
            if (Word(data, 0x0096) == 2 && action is 9 or 10)
            {
                int cell = 0x0cf2 + (data[0x4e22] * 64 + data[0x4e23]) * 3;
                StairEntry stair = MovementEntryRules.EvaluateStair(action, data[cell], 0, null);
                if (stair.Route == MovementEntryRoute.Stopped)
                    return new(false, ReadState(), OriginalTextRecovery.Read(image, stair.MessageId));
                return MoveGeneratedDungeonStair(action);
            }
            bool keepStory = IsKeepStoryTarget(data, action);
            bool levelTwoShadeStory = IsLevelTwoShadeStoryTarget(world, action);
            bool levelTwoShadeStoryReturn = IsLevelTwoShadeStoryReturnTarget(world, action);
            bool levelTwoShadeApproach = IsLevelTwoShadeApproachTarget(world, action);
            bool connector = EpisodeTwoLevelTransitionRecovery.IsConnectorEntry(world, action) ||
                coldStartConnector && action == 1 && data[0x4E23] == 20 && data[0x4E22] == 0 ||
                EpisodeTwoLevelTransitionRecovery.IsColdWalkedConnectorEntry(world, action);
            bool coldConnectorStep = coldStartConnector && EpisodeTwoLevelTransitionRecovery.IsColdStartStep(world, action);
            bool coldWalkedConnector = EpisodeTwoLevelTransitionRecovery.IsColdWalkedConnectorEntry(world, action);
            if (coldStartConnector && !connector && !coldConnectorStep &&
                EpisodeTwoLevelTransitionRecovery.IsColdBlockedStartInput(world, action))
                return new(false, ReadState(), null);
            if (coldStartConnector && !connector && !coldConnectorStep &&
                !(action == 5 && data[0x4E23] == 20 && data[0x4E22] is >= 1 and <= 15))
                throw new NotSupportedException("Cold-start Episode Two supports only captured floor and level-one stair routes.");
            bool returnedDescentStep = EpisodeTwoLevelTransitionRecovery.IsReturnedLevelZeroDescentStep(world, action);
            bool returnedConnector = returnedDescentStep && action == 1;
            bool repeatedLevelOneReturnStep = EpisodeTwoLevelTransitionRecovery.IsReenteredLevelOneReturnStep(world, action);
            bool repeatedReturnStep = EpisodeTwoLevelTransitionRecovery.IsRepeatedReturnDescentStep(world, action);
            bool levelTwoConnector = EpisodeTwoLevelTransitionRecovery.IsLevelTwoConnectorEntry(world, action);
            bool returnedLevelTwoReentry = EpisodeTwoLevelTransitionRecovery.IsReturnedLevelTwoReentry(world, action);
            bool levelTwoReturn = EpisodeTwoLevelTransitionRecovery.IsLevelTwoReturnEntry(world, action);
            bool levelTwoReturnExitStep = EpisodeTwoLevelTransitionRecovery.IsLevelTwoReturnExitStep(world, action);
            bool levelOne = Word(data, 0x0096) == 1;
            bool levelOneReturn = EpisodeTwoLevelTransitionRecovery.IsLevelOneReturnEntry(world, action);
            bool importedConnector = connector && importedPartOne && data[0x4FCE] == 1;
            bool coldConnector = connector && coldStartConnector;
            bool importedLevelTwoConnector = levelTwoConnector && importedPartOne && data[0x4FCE] == 1;
            if (levelOne)
            {
                if (data[0x4FCE] == 1)
                {
                    if (!importedPartOne || levelZeroCache is null)
                        throw new NotSupportedException("C2 imported mode1 level-one movement requires its recovered level-zero cache.");
                    if (coldLevelOneMovement) EpisodeTwoLevelTransitionRecovery.RequireColdLevelOneMovementSource(image, world, action);
                    else EpisodeTwoLevelTransitionRecovery.RequireImportedLevelOneMovementSource(image, world);
                }
                else if (returnedLevelTwoReentry) EpisodeTwoLevelTransitionRecovery.RequireReturnedLevelTwoReentrySource(image, world);
                else if (levelTwoReturnExitStep) EpisodeTwoLevelTransitionRecovery.RequireLevelTwoReturnExitSource(image, world);
                else if (repeatedLevelOneReturnStep) EpisodeTwoLevelTransitionRecovery.RequireReenteredLevelOneReturnSource(image, world);
                else EpisodeTwoLevelTransitionRecovery.RequireLevelOneMovementSource(image, world);
            }
            if ((connector || levelTwoConnector) && data[0x4FCE] == 1 && !importedConnector && !importedLevelTwoConnector && !coldConnector)
                throw new NotSupportedException("C2 imported mode1 connector transition requires unrecovered level-cache save/restore.");
            if ((connector || levelTwoConnector) && data[0x4FCE] != 0 && !importedConnector && !importedLevelTwoConnector && !coldConnector)
                throw new NotSupportedException("C2 connector transition is recovered only for fresh mode0 sessions.");
            byte[]? importedCache = null;
            byte[]? importedLevelOneCache = null;
            if (connector)
            {
                if (coldConnector)
                {
                    EpisodeTwoLevelTransitionRecovery.RequireColdConnectorSource(image, world, action);
                    importedCache = EpisodeTwoLevelCacheRecovery.EncodeUnoccupied(world);
                }
                else if (importedConnector)
                {
                    EpisodeTwoLevelTransitionRecovery.RequireImportedConnectorSource(image, world);
                    importedCache = EpisodeTwoLevelCacheRecovery.EncodeUnoccupied(world);
                }
                else EpisodeTwoLevelTransitionRecovery.RequireFreshConnectorSource(image, world);
            }
            if (returnedDescentStep) EpisodeTwoLevelTransitionRecovery.RequireReturnedLevelZeroSource(image, world);
            if (levelTwoConnector)
            {
                if (importedLevelTwoConnector)
                {
                    EpisodeTwoLevelTransitionRecovery.RequireImportedLevelTwoConnectorSource(image, world, coldLevelOneMovement);
                    if (coldLevelOneMovement)
                    {
                        importedLevelOneCache = EpisodeTwoLevelCacheRecovery.Save(world, nextGeneratedCacheHandle);
                        nextGeneratedCacheHandle = checked((ushort)(nextGeneratedCacheHandle + 2));
                    }
                    else importedLevelOneCache = EpisodeTwoLevelCacheRecovery.EncodeUnoccupied(world);
                }
                else if (returnedLevelTwoReentry) EpisodeTwoLevelTransitionRecovery.RequireReturnedLevelTwoReentrySource(image, world);
                else EpisodeTwoLevelTransitionRecovery.RequireFreshLevelTwoConnectorSource(image, world);
            }
            if (levelTwoReturn) EpisodeTwoLevelTransitionRecovery.RequireLevelTwoReturnSource(image, world);
            bool levelTwo = Word(data, 0x0096) == 2;
            bool returnedLevelTwoArchwayEntry = EpisodeTwoLevelTwoRecovery.IsReturnedLevelTwoArchwayEntry(world, action);
            bool returnedLevelTwoCorridorStep = EpisodeTwoLevelTwoRecovery.IsReturnedLevelTwoCorridorStep(world, action);
            bool levelTwoArchway = IsLevelTwoArchwayEntry(data, action, importedPartOne, returnedLevelTwoArchwayEntry);
            bool levelTwoArchwayReturn = IsLevelTwoArchwayReturn(data, action);
            string? pageText = keepStory ? ReadStoryPage(image, 2) : null;
            string? shadeStoryText = levelTwoShadeStory ? ReadStoryPage(image, 3) : null;
            if (keepStory && !HasFreshKeepStoryState(data))
                throw new NotSupportedException("The keep's repeat-story branch is not recovered.");
            RecoveredEpisodeTwoStartWorld movementWorld = levelTwoConnector || levelTwo ? CloneWorld(world) : world;
            byte[][] movementActors = levelTwo
                ? EpisodeTwoLevelTwoRecovery.RequireSupportedMovementActors(image, movementWorld, action, importedPartOne)
                : levelTwoReturnExitStep
                    ? EpisodeTwoLevelTwoRecovery.RequireReturnedLevelTwoExitStepActors(image, movementWorld, action,
                        BinaryPrimitives.ReadUInt32LittleEndian(movementWorld.Player.Data.AsSpan(0x3D0A)))
                    : returnedLevelTwoReentry
                        ? EpisodeTwoLevelTwoRecovery.RequireReturnedLevelTwoReentryActors(image, movementWorld)
                    : [];
            byte[] movementData = movementWorld.Player.Data;
            bool startLevelRune = Word(movementData, 0x0096) is 0 or 1 &&
                Word(movementData, 0x4F1E) != 0 && Word(movementData, 0x4F20) == 127;
            bool allowKnownDayEffectTick = (levelTwo || startLevelRune) && movementActors.All(actor => (actor[10] & 1) == 0);
            uint previousClock = BinaryPrimitives.ReadUInt32LittleEndian(movementWorld.Player.Data.AsSpan(0x3D0A));
            bool runeBlockedByHelm = Word(movementData, 0x4F1E) != 0 && Word(movementData, 0x4F20) == 127 &&
                Carries(new ItemStore(movementWorld, image), 9, 8);
            bool playerBumpTarget = levelTwo && action == 7 && movementData[0x4E22] == 15 &&
                (movementData[0x4E23] == 14 && movementData[0x0CF2 + (15 * 64 + 13) * 3 + 2] == 42 ||
                 movementData[0x4E23] == 19 && movementData[0x0CF2 + (15 * 64 + 18) * 3 + 2] == 42) ||
                levelTwo && action == 1 && movementData[0x4E23] == 2 && movementData[0x4E22] == 15 &&
                movementData[0x0CF2 + (14 * 64 + 2) * 3 + 2] == 42;
            bool creeperBumpTarget = levelTwo && action == 7 && movementData[0x4E23] == 23 && movementData[0x4E22] == 12 &&
                movementData[0x0CF2 + (12 * 64 + 22) * 3 + 2] == 44;
            if (creeperBumpTarget)
            {
                string message = EpisodeTwoLevelTwoRecovery.RunCapturedCreeperPlayerMelee(image, movementWorld, movementActors, action, previousClock);
                world = movementWorld;
                return new(false, ReadState(), message);
            }
            if (playerBumpTarget)
            {
                string message = EpisodeTwoLevelTwoRecovery.RunCapturedPlayerMelee(image, movementWorld, movementActors, action, previousClock);
                world = movementWorld;
                return new(false, ReadState(), message);
            }
            string? expiredDayEffectMessage = null;
            string? actorMessage = null;
            ushort? queuedExpiryDays = null;
            bool actorsAdvanced = false;
            Action<ushort>? deferQueuedExpiry = levelTwo && Word(movementData, 0x4DEC) != 0
                ? days => queuedExpiryDays = days : null;
            bool queuedExpiryDeferred = deferQueuedExpiry is not null;
            void AdvanceLevelTwoActors()
            {
                actorMessage = EpisodeTwoLevelTwoRecovery.RunSupportedMovementActors(
                    image, movementWorld, movementActors, action, previousClock, importedPartOne);
                actorsAdvanced = true;
            }
            void AdvanceQueuedExpiry()
            {
                if (queuedExpiryDays is not ushort days) return;
                var expiryItems = new ItemStore(movementWorld, image);
                string[] messages = PlayerExpiryQueue.AdvanceEpisodeTwo(
                    movementWorld.Player.Data, expiryItems, days, runeBlockedByHelm);
                expiredDayEffectMessage = messages.Length == 0 ? null : string.Join("\n", messages);
                movementWorld = CommitItemStore(movementWorld, expiryItems);
            }
            bool moved = coldConnector && !coldWalkedConnector || EpisodeTwoPlayerMovementRules.Move(movementWorld.Player.Data, tileDefinitions, action,
                keepStory, connector, levelOne, levelTwoConnector, levelTwo, importedPartOne, returnedDescentStep,
                repeatedLevelOneReturnStep, repeatedReturnStep, coldConnectorStep || coldWalkedConnector, levelTwoReturn,
                levelTwoReturnExitStep, returnedLevelTwoReentry, returnedLevelTwoArchwayEntry || returnedLevelTwoCorridorStep,
                allowKnownDayEffectTick, dayEffectExpired: message => expiredDayEffectMessage = message,
                runeBlockedByHelm: runeBlockedByHelm, allowLevelTwoShadeStory: levelTwoShadeStory || levelTwoShadeStoryReturn,
                advancePlayerExpiry: deferQueuedExpiry,
                beforePlayerPositionUpdate: levelTwoArchway ? () => { AdvanceLevelTwoActors(); AdvanceQueuedExpiry(); } : null);
            if (!actorsAdvanced && moved && (levelTwo || levelTwoReturnExitStep || returnedLevelTwoReentry))
                AdvanceLevelTwoActors();
            if (!levelTwoArchway) AdvanceQueuedExpiry();
            if (moved && connector && importedConnector)
            {
                levelZeroCache = importedCache ?? throw new InvalidDataException("The imported level-zero cache was not captured before the connector move.");
                // shortcut: session tokens represent the shimmed GlobalAlloc handles; replace when native cache handles are restored.
                BinaryPrimitives.WriteUInt16LittleEndian(world.Player.Data.AsSpan(0x3D9C), nextCacheToken++);
                world = EpisodeTwoLevelTransitionRecovery.EnterImportedLevelOne(image, movementWorld);
            }
            else if (moved && connector && coldConnector)
            {
                levelZeroCache = importedCache ?? throw new InvalidDataException("The cold level-zero cache was not captured before the connector move.");
                BinaryPrimitives.WriteUInt16LittleEndian(world.Player.Data.AsSpan(0x3D9C), 0xA000);
                nextGeneratedCacheHandle = Math.Max(nextGeneratedCacheHandle, (ushort)0xA002);
                world = EpisodeTwoLevelTransitionRecovery.EnterImportedLevelOne(image, movementWorld, coldStart: true,
                    coldWalkedConnector: coldWalkedConnector);
                if (!coldWalkedConnector) EpisodeTwoPlayerMovementRules.AdvanceCalendar(world.Player.Data, 25);
                importedPartOne = true;
                coldLevelOneMovement = true;
                coldStartConnector = false;
            }
            else if (moved && connector) world = EpisodeTwoLevelTransitionRecovery.EnterLevelOne(image, movementWorld);
            else if (moved && levelOneReturn) world = EpisodeTwoLevelTransitionRecovery.ReturnToLevelZero(image, movementWorld);
            else if (moved && returnedConnector) world = EpisodeTwoLevelTransitionRecovery.ReenterLevelOne(image, movementWorld);
            else if (moved && levelTwoReturn) world = EpisodeTwoLevelTransitionRecovery.ReturnFromLevelTwo(image, movementWorld);
            else if (moved && levelTwoConnector && importedLevelTwoConnector)
            {
                levelOneCache = importedLevelOneCache ?? throw new InvalidDataException("The imported level-one cache was not captured before the connector move.");
                BinaryPrimitives.WriteUInt16LittleEndian(movementWorld.Player.Data.AsSpan(0x3DC0), coldLevelOneMovement ? (ushort)0xA002 : nextCacheToken++);
                world = EpisodeTwoLevelTransitionRecovery.EnterLevelTwo(image, movementWorld, coldLevelOneMovement, returnedLevelTwoReentry);
                if (coldLevelOneMovement) BinaryPrimitives.WriteUInt16LittleEndian(world.Player.Data.AsSpan(0x3DC0), 0xA002);
            }
            else if (moved && levelTwoConnector)
            {
                if (coldLevelOneMovement) BinaryPrimitives.WriteUInt16LittleEndian(movementWorld.Player.Data.AsSpan(0x3DC0), 0xA002);
                world = EpisodeTwoLevelTransitionRecovery.EnterLevelTwo(image, movementWorld, coldLevelOneMovement, returnedLevelTwoReentry);
                if (coldLevelOneMovement) BinaryPrimitives.WriteUInt16LittleEndian(world.Player.Data.AsSpan(0x3DC0), 0xA002);
            }
            else if (moved) world = movementWorld;
            string? shadeApproachMessage = moved && levelTwoShadeApproach ? RunLevelTwoShadeApproachEvent() : null;
            if (moved && levelTwoShadeStory)
            {
                int shadeCell = 0x0cf2 + (5 * 64 + 3) * 3;
                byte shadeIndex = world.Player.Data[shadeCell + 2];
                byte[] shadeRecord = world.MapObjects[shadeIndex];
                shadeRecord[5] = 0x58;
                if (world.Player.Items.TryGetValue(world.ObjectHandles[shadeIndex], out byte[]? heapRecord))
                    heapRecord[5] = 0x58;
                world.Player.Data[0x0cf2 + (14 * 64 + 9) * 3] = 0x13;
                world.Player.Data[0x4e37] = 1;
                storyPage = 3;
                storyText = shadeStoryText;
            }
            if (moved && keepStory)
            {
                world.Player.Data[0x4E36] = 1;
                BinaryPrimitives.WriteUInt16LittleEndian(world.Player.Data.AsSpan(0x023A), 4);
                storyPage = 2;
                storyText = pageText;
            }
            string? movementMessage = levelTwoArchway
                ? "You feel a chill run down your spine as you pass under the archway!"
                : levelTwoArchwayReturn ? "You feel a sense of relief as you pass under the archway!" : actorMessage;
            if (shadeApproachMessage is not null)
                movementMessage = movementMessage is null ? shadeApproachMessage : movementMessage + "\n" + shadeApproachMessage;
            if (expiredDayEffectMessage is not null)
                movementMessage = movementMessage is null ? expiredDayEffectMessage : queuedExpiryDeferred
                    ? movementMessage + "\n" + expiredDayEffectMessage
                    : expiredDayEffectMessage + "\n" + movementMessage;
            return new(moved, ReadState(), movementMessage);
        }
    }

    static void AdvanceCalendar(byte[] data, ushort elapsed, Action<string>? dayEffectExpired = null,
        bool allowKnownDayEffectTick = false, Action<ushort>? advancePlayerExpiry = null,
        Action<ushort>? advanceDayList = null, Action? advanceMonth = null, bool allowQueuedSleepAction = false,
        Action<ushort>? advanceTimedEffects = null)
    {
        if (!allowQueuedSleepAction) RequireNoGlobParalysisAction(data);
        else if (Word(data, 0x023a) != 0x39)
            throw new NotSupportedException("C2 queued sleep action changed before movement time advanced.");
        EpisodeTwoPlayerMovementRules.AdvanceCalendar(data, elapsed, allowKnownDayEffectTick,
            dayEffectExpired: dayEffectExpired, advancePlayerExpiry: advancePlayerExpiry, advanceDayList: advanceDayList,
            advanceMonth: advanceMonth, advanceTimedEffects: advanceTimedEffects);
    }

    static void AdvanceDeadActionClock(Span<byte> data, ushort elapsed)
    {
        uint clock = BinaryPrimitives.ReadUInt32LittleEndian(data[0x3D0A..]);
        if (uint.MaxValue - clock < elapsed) throw new NotSupportedException("C2 movement clock rollover is not recovered.");
        if (elapsed != 0) data[0x4E2E] = 0;
        BinaryPrimitives.WriteUInt32LittleEndian(data[0x3D0A..], clock + elapsed);
    }

    static void RequireNoGlobParalysisAction(ReadOnlySpan<byte> data)
    {
        if (Word(data, 0x023a) == 0x39)
            throw new NotSupportedException("C2 queued paralysis action 0x39 is only recovered after a generated-floor movement turn.");
    }

    void RequireNoPendingLevelUpChoice()
    {
        if (pendingLevelUpMelee is not null)
            throw new NotSupportedException("Choose a level-up spell before continuing Episode Two.");
    }

    bool DispatchGeneratedQueuedTime(byte[] data, RecoveredEpisodeTwoStartWorld stagedWorld,
        ItemStore items, List<string> messages)
    {
        ushort action = Word(data, 0x023a);
        if (action == 0) return false;
        if (action != 0x39) throw new NotSupportedException($"C2 queued action 0x{action:x4} is not recovered.");
        ushort elapsed = Word(data, 0x023c);
        byte[] calendar = data.AsSpan(0x4d5b, 5).ToArray();
        ItemStore.Put(data, 0x023a, (ushort)0);
        ItemStore.Put(data, 0x023c, (ushort)0);
        ItemStore.Put(data, 0x4a4a, (ushort)1);
        try
        {
            ushort effectTicks = EffectHours(data, elapsed);
            AdvanceCalendar(data, elapsed, messages.Add);
            if (!RunGeneratedFloorActors(data, stagedWorld, items, ReadScheduledActors(data, items),
                    new(data[0x4e23], data[0x4e22]), messages, out _))
                throw new NotSupportedException("C2 queued paralysis time reached an unrecovered actor turn.");
            if (Word(data, 0x023a) != 0)
                throw new NotSupportedException($"C2 queued action 0x{Word(data, 0x023a):x4} was raised during the recovered paralysis wait.");
            AdvanceGeneratedCreatureEffects(data, items, effectTicks);
            if (data[0x4fce] == 4) calendar.CopyTo(data.AsSpan(0x4d5b));
        }
        finally
        {
            ItemStore.Put(data, 0x4a4a, (ushort)0);
        }
        return true;
    }

    EpisodeTwoMoveResult MoveGeneratedDungeonFloor(ushort action, bool capturedLevelNineteenFirstMove = false,
        bool capturedLevelNineteenDownStairRoute = false, bool capturedLevelTwentyFirstMove = false,
        bool capturedLevelTwentySecondFrontier = false, bool capturedLevelTwentyThirdFrontier = false,
        bool capturedLevelTwentyFourthFrontier = false, bool capturedLevelTwentyFifthFrontier = false,
        bool capturedLevelTwentySixthFrontier = false, bool capturedLevelTwentySeventhFrontier = false,
        bool capturedLevelTwentyTenthFrontier = false, bool capturedLevelTwentyEleventhFrontier = false)
    {
        if (action is 9 or 10)
        {
            return MoveGeneratedDungeonStair(action);
        }
        if (action == 42)
            return SearchGeneratedDungeonFloor();
        if (action is < 1 or > 8)
            throw new NotSupportedException("C2 generated-floor actions outside movement, stairs and Search are not recovered.");
        RecoveredEpisodeTwoStartWorld stagedWorld = CloneWorld(world);
        byte[] data = stagedWorld.Player.Data;
        var items = new ItemStore(stagedWorld, image);
        if (generatedFloorNextHandle is ushort nextHandle) items.RestoreNextHandle(nextHandle);
        string levelSixDataHash = Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0, 0x6000)));
        string levelSixHeapHash = HashWorldHeap(stagedWorld);
        bool freshLevelSixInitial = capturedLevelSixFreshEntry && capturedLevelSixFreshFollowupDataSha256 is null &&
            capturedLevelSixFreshDataSha256 == levelSixDataHash && capturedLevelSixFreshHeapSha256 == levelSixHeapHash;
        bool freshLevelSixFollowup = capturedLevelSixFreshEntry && capturedLevelSixFreshThirdDataSha256 is null &&
            capturedLevelSixFreshFollowupDataSha256 == levelSixDataHash &&
            capturedLevelSixFreshFollowupHeapSha256 == levelSixHeapHash;
        bool freshLevelSixThird = capturedLevelSixFreshEntry &&
            capturedLevelSixFreshThirdDataSha256 == levelSixDataHash &&
            capturedLevelSixFreshThirdHeapSha256 == levelSixHeapHash;
        bool freshLevelSixFourth = capturedLevelSixFreshEntry &&
            capturedLevelSixFreshFourthDataSha256 == levelSixDataHash &&
            capturedLevelSixFreshFourthHeapSha256 == levelSixHeapHash;
        bool freshLevelSixFifth = capturedLevelSixFreshEntry &&
            capturedLevelSixFreshFifthDataSha256 == levelSixDataHash &&
            capturedLevelSixFreshFifthHeapSha256 == levelSixHeapHash;
        bool freshLevelSixSixth = capturedLevelSixFreshEntry &&
            capturedLevelSixFreshSixthDataSha256 == levelSixDataHash &&
            capturedLevelSixFreshSixthHeapSha256 == levelSixHeapHash;
        bool freshLevelSixSeventh = capturedLevelSixFreshEntry &&
            capturedLevelSixFreshSeventhDataSha256 == levelSixDataHash &&
            capturedLevelSixFreshSeventhHeapSha256 == levelSixHeapHash;
        bool freshLevelSixEighth = capturedLevelSixFreshEntry &&
            capturedLevelSixFreshEighthDataSha256 == levelSixDataHash &&
            capturedLevelSixFreshEighthHeapSha256 == levelSixHeapHash;
        bool freshLevelSixNinth = capturedLevelSixFreshEntry && IsCapturedLevelSixNinthFrontier(levelSixDataHash, levelSixHeapHash);
        freshLevelSixNinth &= capturedLevelSixFreshNinthDataSha256 == levelSixDataHash &&
            capturedLevelSixFreshNinthHeapSha256 == levelSixHeapHash;
        bool freshLevelSixTenth = capturedLevelSixFreshEntry && IsCapturedLevelSixTenthFrontier(levelSixDataHash, levelSixHeapHash) &&
            capturedLevelSixFreshTenthDataSha256 == levelSixDataHash &&
            capturedLevelSixFreshTenthHeapSha256 == levelSixHeapHash;
        bool freshLevelSixEleventh = capturedLevelSixFreshEntry && IsCapturedLevelSixEleventhFrontier(levelSixDataHash, levelSixHeapHash) &&
            capturedLevelSixFreshEleventhDataSha256 == levelSixDataHash &&
            capturedLevelSixFreshEleventhHeapSha256 == levelSixHeapHash;
        bool freshLevelSixTwelfth = capturedLevelSixFreshEntry && IsCapturedLevelSixTwelfthFrontier(levelSixDataHash, levelSixHeapHash) &&
            capturedLevelSixFreshTwelfthDataSha256 == levelSixDataHash &&
            capturedLevelSixFreshTwelfthHeapSha256 == levelSixHeapHash;
        bool freshLevelSixThirteenth = capturedLevelSixFreshEntry && IsCapturedLevelSixThirteenthFrontier(levelSixDataHash, levelSixHeapHash) &&
            capturedLevelSixFreshThirteenthDataSha256 == levelSixDataHash &&
            capturedLevelSixFreshThirteenthHeapSha256 == levelSixHeapHash;
        bool freshLevelSixFourteenth = capturedLevelSixFreshEntry && IsCapturedLevelSixFourteenthFrontier(levelSixDataHash, levelSixHeapHash) &&
            capturedLevelSixFreshFourteenthDataSha256 == levelSixDataHash &&
            capturedLevelSixFreshFourteenthHeapSha256 == levelSixHeapHash;
        bool freshLevelSixFifteenth = capturedLevelSixFreshEntry && IsCapturedLevelSixFifteenthFrontier(levelSixDataHash, levelSixHeapHash) &&
            capturedLevelSixFreshFifteenthDataSha256 == levelSixDataHash &&
            capturedLevelSixFreshFifteenthHeapSha256 == levelSixHeapHash;
        bool freshLevelSixSixteenth = capturedLevelSixFreshEntry && IsCapturedLevelSixSixteenthFrontier(levelSixDataHash, levelSixHeapHash) &&
            capturedLevelSixFreshSixteenthDataSha256 == levelSixDataHash &&
            capturedLevelSixFreshSixteenthHeapSha256 == levelSixHeapHash;
        bool freshLevelSixSeventeenth = capturedLevelSixFreshEntry && IsCapturedLevelSixSeventeenthFrontier(levelSixDataHash, levelSixHeapHash) &&
            capturedLevelSixFreshSeventeenthDataSha256 == levelSixDataHash &&
            capturedLevelSixFreshSeventeenthHeapSha256 == levelSixHeapHash;
        bool freshLevelSixEighteenth = capturedLevelSixFreshEntry && IsCapturedLevelSixEighteenthFrontier(levelSixDataHash, levelSixHeapHash) &&
            capturedLevelSixFreshEighteenthDataSha256 == levelSixDataHash &&
            capturedLevelSixFreshEighteenthHeapSha256 == levelSixHeapHash;
        bool freshLevelSixBump = capturedLevelSixFreshEntry && action == 5 &&
            capturedLevelSixFreshBumpDataSha256 == levelSixDataHash &&
            capturedLevelSixFreshBumpHeapSha256 == levelSixHeapHash;
        bool freshLevelSixMove = Word(data, 0x0096) == 6 &&
            (freshLevelSixInitial || freshLevelSixFollowup || freshLevelSixThird ||
             freshLevelSixFourth || freshLevelSixFifth || freshLevelSixSixth || freshLevelSixSeventh ||
             freshLevelSixEighth || freshLevelSixNinth || freshLevelSixTenth || freshLevelSixEleventh ||
             freshLevelSixTwelfth || freshLevelSixThirteenth || freshLevelSixFourteenth || freshLevelSixFifteenth || freshLevelSixSixteenth || freshLevelSixSeventeenth || freshLevelSixEighteenth || freshLevelSixBump);
        if (Word(data, 0x0096) == 6 && !capturedLevelSixFloor && !freshLevelSixMove)
            throw new NotSupportedException("C2 level-six movement requires the captured cached return floor in this session.");
        if (Word(data, 0x0096) == 7 && !capturedLevelSevenFloor)
            throw new NotSupportedException("C2 level-seven movement requires the captured generated floor in this session.");
        Span<byte> calendar = stackalloc byte[4];
        data.AsSpan(0x4d5b, 4).CopyTo(calendar);
        var actorTarget = new MapPosition(data[0x4e23], data[0x4e22]);
        MapPosition? destination = action is >= 1 and <= 8
            ? MovementRules.GetBoundedDestination(action, actorTarget, (short)Word(data, 0x038a), (short)Word(data, 0x0388), 0)?.Position
            : null;
        byte trapIndex = 0;
        bool supportedSpikeTrap = false;
        bool randomTrapdoor = false;
        bool allowFloorObject = false;
        bool supportedPoisonQueue = Word(data, 0x040c) != 0 && Word(data, 0x0096) is 5 or 13;
        Action<ushort>? advanceTimedEffects = supportedPoisonQueue ? days =>
        {
            TimedDamageQueue.RequireSupported(data, items, 0x040c, 0x040c);
            TimedDamageQueue.Advance(data, items, 0x040c, days,
                effect => EpisodeTwoCreatureAttackActions.ApplyTimedPoisonGas(data, image, effect));
        } : null;
        if (destination is { } target)
        {
            int cell = 0x0cf2 + (target.Y * 64 + target.X) * 3;
            byte objectIndex = data[cell + 2];
            if ((capturedLevelTwentyTenthFrontier || capturedLevelTwentyEleventhFrontier) &&
                Word(data, 0x0096) == 20 && Word(data, 0x4FD2) != 0)
            {
                byte[]? occupyingActor = ReadScheduledActors(data, items).FirstOrDefault(actor =>
                    (actor[10] & 1) != 0 && actor[22] == target.Y && actor[23] == target.X);
                if (occupyingActor is not null)
                {
                    if (!EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelTwentyStoneGiant(20, occupyingActor) &&
                        !EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelTwentyHornedDevil(20, occupyingActor))
                        throw new NotSupportedException("C2 level-twenty collision with an unrecovered creature is not recovered.");
                    return BumpGeneratedFloorMelee(stagedWorld, 0,
                        capturedLevelTwentyFirstMove, capturedLevelTwentySecondFrontier,
                        capturedLevelTwentyThirdFrontier, capturedLevelTwentyFourthFrontier,
                        capturedLevelTwentyFifthFrontier, capturedLevelTwentySixthFrontier,
                        capturedLevelTwentySeventhFrontier,
                        actorHandleOverride: BinaryPrimitives.ReadUInt16LittleEndian(occupyingActor.AsSpan(28)),
                        allowCapturedLevelTwentyTenthFrontier: capturedLevelTwentyTenthFrontier,
                        allowCapturedLevelTwentyEleventhFrontier: capturedLevelTwentyEleventhFrontier);
                }
            }
            if ((data[cell + 1] & 1) == 0 && objectIndex != 0 &&
                stagedWorld.MapObjects.TryGetValue(objectIndex, out byte[]? floorObject) && floorObject.Length >= 8 &&
                Word(floorObject, 0) == 0 && Word(floorObject, 2) != 0)
                allowFloorObject = true;
            if ((data[cell + 1] & 1) == 0 && objectIndex != 0 &&
                stagedWorld.MapObjects.TryGetValue(objectIndex, out byte[]? mapObject) && mapObject.Length >= 8 &&
                Word(mapObject, 0) != 0)
            {
                byte[] targetRecord = new ItemStore(stagedWorld, image).Record(Word(mapObject, 0));
                bool supportedTarget = targetRecord.Length is 38 or 50 &&
                    (Word(data, 0x0096) is 3 or 5 && targetRecord[1] is 3 or 12 or 19 or 31 or 35 or 47 or 53 or 83 or 93 or 106 ||
                     Word(data, 0x0096) == 3 && targetRecord[1] is 65 or 115 ||
                     Word(data, 0x0096) == 3 && targetRecord[1] == 36 ||
                     Word(data, 0x0096) == 3 && targetRecord[1] == 66 ||
                     Word(data, 0x0096) == 4 && targetRecord.Length == 38 && targetRecord[1] == 115 ||
                     Word(data, 0x0096) == 3 && targetRecord[1] == 73 ||
                     Word(data, 0x0096) == 3 && targetRecord[1] == 104 ||
                     Word(data, 0x0096) == 4 && targetRecord[1] == 8 ||
                     Word(data, 0x0096) == 4 && targetRecord.Length == 38 && targetRecord[1] is 29 or 83) ||
                    targetRecord.Length == 42 &&
                    (Word(data, 0x0096) == 3 && targetRecord[1] is 2 or 20 ||
                     Word(data, 0x0096) == 4 && targetRecord[1] is 30 or 97) ||
                    EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelEightCreature(
                        Word(data, 0x0096), targetRecord) ||
                    EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelNineCreature(
                        Word(data, 0x0096), targetRecord) ||
                    EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelSixTroll(
                        Word(data, 0x0096), targetRecord) ||
                    EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelSixPlayerMelee(
                        Word(data, 0x0096), targetRecord) ||
                    EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelElevenBullMan(
                        Word(data, 0x0096), targetRecord) ||
                    EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelTwentyHornedDevil(
                        Word(data, 0x0096), targetRecord) ||
                    EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelTwentyStoneGiant(
                        Word(data, 0x0096), targetRecord) ||
                    EpisodeTwoGeneratedPlayerMeleeActions.SupportsLevelFiveYoungAdultGreenDragon(
                        Word(data, 0x0096), targetRecord);
                if (supportedTarget)
                    return BumpGeneratedFloorMelee(stagedWorld, objectIndex, capturedLevelTwentyFirstMove,
                        capturedLevelTwentySecondFrontier, capturedLevelTwentyThirdFrontier, capturedLevelTwentyFourthFrontier,
                        capturedLevelTwentyFifthFrontier, capturedLevelTwentySixthFrontier,
                        capturedLevelTwentySeventhFrontier);
            }
            if ((data[cell + 1] & 1) != 0)
            {
                supportedSpikeTrap = EpisodeTwoDungeonTrapActions.Supports(data, tileCategories, stagedWorld.MapObjects, target, out trapIndex);
                randomTrapdoor = !supportedSpikeTrap && EpisodeTwoDungeonTrapActions.IsRandomTrapdoor(
                    data, tileCategories, stagedWorld.MapObjects, target);
                if (!supportedSpikeTrap && !randomTrapdoor)
                    throw new NotSupportedException("This C2 generated-floor event or trap type is not recovered.");
            }
        }
        var expiryMessages = new List<string>();
        ushort effectTicks = 0;
        ushort movementElapsed = 0;
        ushort actionTime = 0;
        bool advancePlayerExpiry = !randomTrapdoor &&
            (Word(data, 0x4DEC) != 0 || Word(data, 0x4F1E) != 0 &&
             Word(data, 0x4F20) is 3 or (>= 35 and <= 37) or 62 or 93);
        bool deferCalendarUntilTrap = supportedSpikeTrap || advancePlayerExpiry;
        if (destination is { } effectDestination && !randomTrapdoor)
        {
            int effectCell = 0x0cf2 + (effectDestination.Y * 64 + effectDestination.X) * 3;
            actionTime = data[effectCell] == 0x10 ? (ushort)100 : (ushort)50;
            movementElapsed = ActionCostRules.ScaleRatio(
                ActionCostRules.ScalePercent(actionTime, Word(data, 0x4e1e)), Word(data, 0x4e1c), Word(data, 0x4e1a));
            effectTicks = EffectHours(data, movementElapsed);
        }
        // Native runs the scorpion's due turn (which may insert another type32 poison) before the day-rollover
        // effect tick. Defer this level-five calendar phase so the player position and actor records are current first.
        bool deferCalendarForPoisonActors = supportedPoisonQueue && Word(data, 0x0096) == 5 &&
            !deferCalendarUntilTrap && !randomTrapdoor;
        var actorMessages = new List<string>();
        bool actorsAdvanced = false;
        void AdvanceActors()
        {
            byte[][] actors = Word(data, 0x4FD2) == 0 ? [] : ReadScheduledActors(data, items);
            if (!RunGeneratedFloorActors(data, stagedWorld, items, actors,
                    new(data[0x4e23], data[0x4e22]), actorMessages, out _,
                    allowCapturedRandomMoves: Word(data, 0x0096) == 5 || freshLevelSixNinth || freshLevelSixTenth ||
                        freshLevelSixEleventh || freshLevelSixTwelfth || freshLevelSixThirteenth || freshLevelSixFourteenth || freshLevelSixFifteenth || freshLevelSixSixteenth || freshLevelSixSeventeenth || freshLevelSixEighteenth,
                    allowCapturedLevelNineteenDownStairRoute: capturedLevelNineteenDownStairRoute,
                    allowCapturedLevelTwentyFirstMove: capturedLevelTwentyFirstMove,
                    allowCapturedLevelTwentySecondFrontier: capturedLevelTwentySecondFrontier,
                    allowCapturedLevelTwentyThirdFrontier: capturedLevelTwentyThirdFrontier,
                    allowCapturedLevelTwentyFourthFrontier: capturedLevelTwentyFourthFrontier,
                    allowCapturedLevelTwentyFifthFrontier: capturedLevelTwentyFifthFrontier,
                    allowCapturedLevelTwentySixthFrontier: capturedLevelTwentySixthFrontier,
                    allowCapturedLevelTwentySeventhFrontier: capturedLevelTwentySeventhFrontier,
                    allowCapturedLevelTwentyTenthFrontier: capturedLevelTwentyTenthFrontier,
                    allowCapturedLevelTwentyEleventhFrontier: capturedLevelTwentyEleventhFrontier))
                throw new NotSupportedException("C2 generated-floor movement is recovered only while every actor remains on a supported branch.");
        }
        if (!EpisodeTwoPlayerMovementRules.MoveGeneratedDungeonFloorStep(data, tileDefinitions, tileRevealMarkers, action,
                supportedSpikeTrap || randomTrapdoor, allowFloorObject, allowCapturedRouteDoor: capturedLevelTwelveRouteTurn,
                allowCapturedLevelThirteenMove: Word(data, 0x0096) == 13,
                allowCapturedLevelNineteenMove: capturedLevelNineteenFirstMove,
                allowCapturedLevelTwentyMove: capturedLevelTwentyFirstMove || capturedLevelTwentySecondFrontier ||
                    capturedLevelTwentyThirdFrontier || capturedLevelTwentyFourthFrontier || capturedLevelTwentyFifthFrontier || capturedLevelTwentySixthFrontier || capturedLevelTwentySeventhFrontier,
                advanceCalendar: !randomTrapdoor && !deferCalendarUntilTrap && !deferCalendarForPoisonActors,
                dayEffectExpired: expiryMessages.Add, advanceTimedEffects: advanceTimedEffects))
        {
            if (freshLevelSixMove) AdvanceFreshLevelSixMovement(freshLevelSixInitial, freshLevelSixFollowup,
                freshLevelSixThird, freshLevelSixFourth, freshLevelSixFifth, freshLevelSixSixth,
                freshLevelSixSeventh, freshLevelSixEighth, freshLevelSixNinth, freshLevelSixTenth,
                freshLevelSixEleventh, freshLevelSixTwelfth, freshLevelSixThirteenth, freshLevelSixFourteenth, freshLevelSixFifteenth, freshLevelSixSixteenth, freshLevelSixSeventeenth, stagedWorld);
            return new(false, ReadState());
        }
        if (deferCalendarForPoisonActors)
        {
            if (movementElapsed != 0) data[0x4E2E] = 0;
            AdvanceCalendar(data, movementElapsed, dayEffectExpired: expiryMessages.Add,
                advancePlayerExpiry: days =>
                {
                    AdvanceActors();
                    actorsAdvanced = true;
                    if (data[0x4FCE] == 4 || Word(data, 0x040E) != 0 || Word(data, 0x425A) != 0 ||
                        Word(data, 0x4EE6) != 0 || Word(data, 0x023A) != 0)
                        throw new NotSupportedException("C2 poison day rollover after a lethal actor turn or a new queued action is not recovered.");
                    expiryMessages.AddRange(PlayerExpiryQueue.AdvanceEpisodeTwo(data, items, days, Carries(items, 9, 8)));
                }, advanceTimedEffects: advanceTimedEffects);
        }
        if (randomTrapdoor)
        {
            var transition = EpisodeTwoDungeonTrapActions.TriggerRandomTrapdoor(image, data, stagedWorld.MapObjects,
                stagedWorld.ObjectHandles, items, destination!.Value);
            stagedWorld = stagedWorld with
            {
                Player = stagedWorld.Player with { Items = items.Records.ToDictionary(pair => pair.Key, pair => pair.Value) }
            };
            return MoveGeneratedDungeonFloorToLevel(stagedWorld, transition.DestinationLevel, null, null,
                [transition.Message], actionAlreadyAdvanced: false);
        }
        byte triggeredTrapKind = supportedSpikeTrap ? (byte)(stagedWorld.MapObjects[trapIndex][4] & 0x7f) : (byte)0;
        string[] trapMessages = supportedSpikeTrap
            ? EpisodeTwoDungeonTrapActions.Trigger(image, data, stagedWorld.MapObjects, stagedWorld.ObjectHandles, items,
                tileDefinitions, tileCategories, tileRevealMarkers, trapIndex)
            : [];
        if (supportedSpikeTrap && triggeredTrapKind == 18)
        {
            movementElapsed = ActionCostRules.ScaleRatio(
                ActionCostRules.ScalePercent(actionTime, Word(data, 0x4e1e)), Word(data, 0x4e1c), Word(data, 0x4e1a));
            effectTicks = EffectHours(data, movementElapsed);
        }
        bool deadFromTrap = supportedSpikeTrap && data[0x4FCE] == 4;
        if (supportedSpikeTrap && data[0x0cf2 + (destination!.Value.Y * 64 + destination.Value.X) * 3 + 2] == 0)
        {
            var mapObjects = stagedWorld.MapObjects.ToDictionary(pair => pair.Key, pair => pair.Value);
            var objectHandles = stagedWorld.ObjectHandles.ToDictionary(pair => pair.Key, pair => pair.Value);
            mapObjects.Remove(trapIndex);
            objectHandles.Remove(trapIndex);
            stagedWorld = stagedWorld with { MapObjects = mapObjects, ObjectHandles = objectHandles };
        }
        if (deadFromTrap)
        {
            AdvanceDeadActionClock(data, movementElapsed);
            byte[][] actors = Word(data, 0x4FD2) == 0 ? [] : ReadScheduledActors(data, items);
            // Native1040:0bb6 stops after its first actor callback when phase4 is set.
            if (actors.Length != 0 && !RunGeneratedFloorActors(data, stagedWorld, items, actors[..1],
                    new(data[0x4e23], data[0x4e22]), actorMessages, out _))
                throw new NotSupportedException("C2 lethal trap movement is unsupported for the first scheduled actor.");
            actorsAdvanced = true;
        }
        else if (advancePlayerExpiry)
            AdvanceCalendar(data, movementElapsed, expiryMessages.Add, advancePlayerExpiry: days =>
            {
                AdvanceActors();
                actorsAdvanced = true;
                if (data[0x4FCE] == 4 || Word(data, 0x040C) != 0 || Word(data, 0x040E) != 0 ||
                    Word(data, 0x425A) != 0 || Word(data, 0x4EE6) != 0 || Word(data, 0x023A) != 0)
                    throw new NotSupportedException("C2 movement expiry after a lethal actor turn or a new timed or queued action is not recovered.");
                expiryMessages.AddRange(PlayerExpiryQueue.AdvanceEpisodeTwo(data, items, days, Carries(items, 9, 8)));
            });
        else if (supportedSpikeTrap)
            AdvanceCalendar(data, movementElapsed, expiryMessages.Add,
                allowQueuedSleepAction: Word(data, 0x023a) == 0x39);
        if (!actorsAdvanced) AdvanceActors();
        bool queuedTimeDispatched = !deadFromTrap && DispatchGeneratedQueuedTime(data, stagedWorld, items, actorMessages);
        if (!deadFromTrap) AdvanceGeneratedCreatureEffects(data, items, effectTicks);
        if (data[0x4fce] == 4 && !queuedTimeDispatched && data[0x4d5b] == calendar[0])
            calendar.CopyTo(data.AsSpan(0x4d5b));
        stagedWorld = stagedWorld with
        {
            Player = stagedWorld.Player with { Items = items.Records.ToDictionary(pair => pair.Key, pair => pair.Value) }
        };
        world = stagedWorld;
        generatedFloorNextHandle = items.NextHandle;
        if (freshLevelSixMove) AdvanceFreshLevelSixMovement(freshLevelSixInitial, freshLevelSixFollowup,
            freshLevelSixThird, freshLevelSixFourth, freshLevelSixFifth, freshLevelSixSixth,
            freshLevelSixSeventh, freshLevelSixEighth, freshLevelSixNinth, freshLevelSixTenth,
            freshLevelSixEleventh, freshLevelSixTwelfth, freshLevelSixThirteenth, freshLevelSixFourteenth, freshLevelSixFifteenth, freshLevelSixSixteenth, freshLevelSixSeventeenth, stagedWorld);
        IEnumerable<string> orderedMessages = supportedSpikeTrap
            ? trapMessages.Concat(actorMessages).Concat(expiryMessages)
            : actorsAdvanced ? actorMessages.Concat(expiryMessages) : expiryMessages.Concat(actorMessages);
        string message = string.Join("\n", orderedMessages);
        return new(true, ReadState(), message.Length == 0 ? null : message);
    }

    void AdvanceFreshLevelSixMovement(bool initial, bool followup, bool third, bool fourth, bool fifth, bool sixth,
        bool seventh, bool eighth, bool ninth, bool tenth, bool eleventh, bool twelfth, bool thirteenth, bool fourteenth, bool fifteenth, bool sixteenth, bool seventeenth,
        RecoveredEpisodeTwoStartWorld state)
    {
        string dataHash = Convert.ToHexStringLower(SHA256.HashData(state.Player.Data.AsSpan(0, 0x6000)));
        string heapHash = HashWorldHeap(state);
        if (initial && CapturedLevelSixSecondMoveInputs.Contains($"{dataHash}:{heapHash}"))
        {
            capturedLevelSixFreshFollowupDataSha256 = dataHash;
            capturedLevelSixFreshFollowupHeapSha256 = heapHash;
        }
        else if (followup && CapturedLevelSixThirdMoveInputs.Contains($"{dataHash}:{heapHash}"))
        {
            capturedLevelSixFreshThirdDataSha256 = dataHash;
            capturedLevelSixFreshThirdHeapSha256 = heapHash;
        }
        else if (third && $"{dataHash}:{heapHash}" == CapturedLevelSixFourthMoveInput)
        {
            capturedLevelSixFreshFourthDataSha256 = dataHash;
            capturedLevelSixFreshFourthHeapSha256 = heapHash;
        }
        else if (fourth && CapturedLevelSixFifthMoveInputs.Contains($"{dataHash}:{heapHash}"))
        {
            capturedLevelSixFreshFifthDataSha256 = dataHash;
            capturedLevelSixFreshFifthHeapSha256 = heapHash;
        }
        else if (fifth && dataHash == "bb30cd5d2492d987c4ca98fb4e8cde7204ede7024e35ebf89dca7ff947123025" &&
                 heapHash == "51b04ebb8e225da5e3433dbc52ebf63149fb4009ef2674eee58d88ec4b9e4fea")
        {
            capturedLevelSixFreshSixthDataSha256 = dataHash;
            capturedLevelSixFreshSixthHeapSha256 = heapHash;
        }
        else if (sixth && dataHash == "f438fe857acb39fb7d9a498d2a4e01eaeaf6e9cf7b33b0daf543d5d5a942ba0f" &&
                 heapHash == "f96299c77f1ffc5482b99cfa26cfb2cf42dc7f510958ab895e32ff241cc9745f")
        {
            capturedLevelSixFreshSeventhDataSha256 = dataHash;
            capturedLevelSixFreshSeventhHeapSha256 = heapHash;
        }
        else if (seventh && dataHash == "841329e2fc53a8cc7c03d29e25d9ddbd29dd198299a9e527f2c552767af3ca3c" &&
                 heapHash == "b05cb66135b54145131bbc96aa9a6b7d10524edaf80d37a9795ea3976b14208d")
        {
            capturedLevelSixFreshEighthDataSha256 = dataHash;
            capturedLevelSixFreshEighthHeapSha256 = heapHash;
        }
        else if (eighth && IsCapturedLevelSixNinthFrontier(dataHash, heapHash))
        {
            capturedLevelSixFreshNinthDataSha256 = dataHash;
            capturedLevelSixFreshNinthHeapSha256 = heapHash;
        }
        else if (ninth && IsCapturedLevelSixTenthFrontier(dataHash, heapHash))
        {
            capturedLevelSixFreshTenthDataSha256 = dataHash;
            capturedLevelSixFreshTenthHeapSha256 = heapHash;
        }
        else if (tenth && IsCapturedLevelSixEleventhFrontier(dataHash, heapHash))
        {
            capturedLevelSixFreshEleventhDataSha256 = dataHash;
            capturedLevelSixFreshEleventhHeapSha256 = heapHash;
        }
        else if (eleventh && IsCapturedLevelSixTwelfthFrontier(dataHash, heapHash))
        {
            capturedLevelSixFreshTwelfthDataSha256 = dataHash;
            capturedLevelSixFreshTwelfthHeapSha256 = heapHash;
        }
        else if (twelfth && IsCapturedLevelSixThirteenthFrontier(dataHash, heapHash))
        {
            capturedLevelSixFreshThirteenthDataSha256 = dataHash;
            capturedLevelSixFreshThirteenthHeapSha256 = heapHash;
        }
        else if (thirteenth && IsCapturedLevelSixFourteenthFrontier(dataHash, heapHash))
        {
            capturedLevelSixFreshFourteenthDataSha256 = dataHash;
            capturedLevelSixFreshFourteenthHeapSha256 = heapHash;
        }
        else if (fourteenth && IsCapturedLevelSixFifteenthFrontier(dataHash, heapHash))
        {
            capturedLevelSixFreshFifteenthDataSha256 = dataHash;
            capturedLevelSixFreshFifteenthHeapSha256 = heapHash;
        }
        else if (fifteenth && IsCapturedLevelSixSixteenthFrontier(dataHash, heapHash))
        {
            capturedLevelSixFreshSixteenthDataSha256 = dataHash;
            capturedLevelSixFreshSixteenthHeapSha256 = heapHash;
        }
        else if (sixteenth && IsCapturedLevelSixSeventeenthFrontier(dataHash, heapHash))
        {
            capturedLevelSixFreshSeventeenthDataSha256 = dataHash;
            capturedLevelSixFreshSeventeenthHeapSha256 = heapHash;
        }
        else if (seventeenth && IsCapturedLevelSixEighteenthFrontier(dataHash, heapHash))
        {
            capturedLevelSixFreshEighteenthDataSha256 = dataHash;
            capturedLevelSixFreshEighteenthHeapSha256 = heapHash;
        }
        else if (third && $"{dataHash}:{heapHash}" == CapturedLevelSixTrollBumpInput)
        {
            capturedLevelSixFreshFollowupDataSha256 = null;
            capturedLevelSixFreshFollowupHeapSha256 = null;
            capturedLevelSixFreshThirdDataSha256 = null;
            capturedLevelSixFreshThirdHeapSha256 = null;
            capturedLevelSixFreshBumpDataSha256 = dataHash;
            capturedLevelSixFreshBumpHeapSha256 = heapHash;
        }
        else ClearLevelSixFreshMovement();
    }

    void ClearLevelSixFreshMovement()
    {
        capturedLevelSixFreshEntry = false;
        capturedLevelSixFreshDataSha256 = null;
        capturedLevelSixFreshHeapSha256 = null;
        capturedLevelSixFreshFollowupDataSha256 = null;
        capturedLevelSixFreshFollowupHeapSha256 = null;
        capturedLevelSixFreshThirdDataSha256 = null;
        capturedLevelSixFreshThirdHeapSha256 = null;
        capturedLevelSixFreshFourthDataSha256 = null;
        capturedLevelSixFreshFourthHeapSha256 = null;
        capturedLevelSixFreshFifthDataSha256 = null;
        capturedLevelSixFreshFifthHeapSha256 = null;
        capturedLevelSixFreshSixthDataSha256 = null;
        capturedLevelSixFreshSixthHeapSha256 = null;
        capturedLevelSixFreshSeventhDataSha256 = null;
        capturedLevelSixFreshSeventhHeapSha256 = null;
        capturedLevelSixFreshEighthDataSha256 = null;
        capturedLevelSixFreshEighthHeapSha256 = null;
        capturedLevelSixFreshNinthDataSha256 = null;
        capturedLevelSixFreshNinthHeapSha256 = null;
        capturedLevelSixFreshTenthDataSha256 = null;
        capturedLevelSixFreshTenthHeapSha256 = null;
        capturedLevelSixFreshEleventhDataSha256 = null;
        capturedLevelSixFreshEleventhHeapSha256 = null;
        capturedLevelSixFreshTwelfthDataSha256 = null;
        capturedLevelSixFreshTwelfthHeapSha256 = null;
        capturedLevelSixFreshThirteenthDataSha256 = null;
        capturedLevelSixFreshThirteenthHeapSha256 = null;
        capturedLevelSixFreshFourteenthDataSha256 = null;
        capturedLevelSixFreshFourteenthHeapSha256 = null;
        capturedLevelSixFreshFifteenthDataSha256 = null;
        capturedLevelSixFreshFifteenthHeapSha256 = null;
        capturedLevelSixFreshSixteenthDataSha256 = null;
        capturedLevelSixFreshSixteenthHeapSha256 = null;
        capturedLevelSixFreshSeventeenthDataSha256 = null;
        capturedLevelSixFreshSeventeenthHeapSha256 = null;
        capturedLevelSixFreshEighteenthDataSha256 = null;
        capturedLevelSixFreshEighteenthHeapSha256 = null;
        capturedLevelSixFreshBumpDataSha256 = null;
        capturedLevelSixFreshBumpHeapSha256 = null;
    }

    void ClearLevelSixSearchFollowup()
    {
        capturedLevelSixSearchFollowupsRemaining = 0;
        capturedLevelSixSearchFollowupDataSha256 = null;
        capturedLevelSixSearchFollowupHeapSha256 = null;
    }

    EpisodeTwoMoveResult BumpGeneratedFloorMelee(RecoveredEpisodeTwoStartWorld stagedWorld, byte objectIndex,
        bool allowCapturedLevelTwentyFirstMove = false, bool allowCapturedLevelTwentySecondFrontier = false,
        bool allowCapturedLevelTwentyThirdFrontier = false, bool allowCapturedLevelTwentyFourthFrontier = false,
        bool allowCapturedLevelTwentyFifthFrontier = false, bool allowCapturedLevelTwentySixthFrontier = false,
        bool allowCapturedLevelTwentySeventhFrontier = false, ushort? actorHandleOverride = null,
        bool allowCapturedLevelTwentyTenthFrontier = false, bool allowCapturedLevelTwentyEleventhFrontier = false,
        bool allowCapturedLevelTwentyArrivalAction9 = false, bool preserveLevelTwentyArrivalSpecies24Target = false)
    {
        byte[] data = stagedWorld.Player.Data;
        var items = new ItemStore(stagedWorld, image);
        if (generatedFloorNextHandle is ushort nextHandle) items.RestoreNextHandle(nextHandle);
        byte[]? mapObject = objectIndex == 0 ? null : stagedWorld.MapObjects.GetValueOrDefault(objectIndex);
        if (actorHandleOverride is null && (mapObject is null || mapObject.Length < 8))
            throw new NotSupportedException("C2 generated-floor player melee target map object is not recovered.");
        ushort actorHandle = actorHandleOverride ?? Word(mapObject!, 0);
        byte[] actor = items.Record(actorHandle);
        bool alreadyAlerted = (actor[10] & 0x80) != 0;
        EpisodeTwoGeneratedMeleeResult attack = EpisodeTwoGeneratedPlayerMeleeActions.Run(image, data, actor, items);
        if (!alreadyAlerted) AlertGeneratedActors(data, items, actor);
        var progressionMessages = new List<string>();
        EpisodeTwoExperienceProgress? progress = null;
        if (attack.LevelUpPending)
        {
            progress = new(data, attack.ExperienceAward, request =>
            {
                if (request.Kind is ExperienceCall.LevelMessage or ExperienceCall.LearnMessage)
                    progressionMessages.Add(ProgressionTextRecovery.Read(image, request));
            });
            if (!progress.IsComplete)
            {
                if (objectIndex == 0)
                    throw new NotSupportedException("C2 level-twenty creature collision with a pending level-up choice is not recovered.");
                stagedWorld = stagedWorld with
                {
                    Player = stagedWorld.Player with { Items = items.Records.ToDictionary(pair => pair.Key, pair => pair.Value) }
                };
                world = stagedWorld;
                generatedFloorNextHandle = items.NextHandle;
                pendingLevelUpMelee = new(progress, stagedWorld, items, objectIndex, actorHandle,
                    attack.DeathMessage, progressionMessages);
                ClearLevelSixFreshMovement();
                return new(false, ReadState(), string.Join("\n", new[] { attack.AttackMessage }.Concat(progressionMessages)));
            }
        }

        var initialMessages = new List<string> { attack.AttackMessage };
        initialMessages.AddRange(progressionMessages);
        EpisodeTwoMoveResult result = FinishGeneratedFloorMelee(stagedWorld, items, objectIndex, actorHandle, attack.Killed,
            attack.Killed ? attack.DeathMessage : null, initialMessages, resumeAfterChoice: false,
            allowCapturedLevelTwentyFirstMove, allowCapturedLevelTwentySecondFrontier,
            allowCapturedLevelTwentyThirdFrontier, allowCapturedLevelTwentyFourthFrontier,
            allowCapturedLevelTwentyFifthFrontier, allowCapturedLevelTwentySixthFrontier,
            allowCapturedLevelTwentySeventhFrontier, allowCapturedLevelTwentyTenthFrontier,
            allowCapturedLevelTwentyEleventhFrontier, allowCapturedLevelTwentyArrivalAction9,
            preserveLevelTwentyArrivalSpecies24Target);
        ClearLevelSixFreshMovement();
        return result;
    }

    public EpisodeTwoLevelUpResult ChooseLevelUpSpell(int index)
    {
        lock (gate)
        {
            PendingLevelUpMelee pending = pendingLevelUpMelee ??
                throw new ArgumentException("There is no pending Episode Two level-up spell choice.", nameof(index));
            pending.ProgressMessages.Clear();
            pending.Progress.Choose(index);
            if (!pending.Progress.IsComplete)
            {
                pendingLevelUpMelee = pending;
                return new(ReadState(), pending.ProgressMessages.ToArray());
            }
            EpisodeTwoMoveResult continued = FinishGeneratedFloorMelee(pending.World, pending.Items,
                pending.ObjectIndex, pending.ActorHandle, true, pending.DeathMessage,
                pending.ProgressMessages, resumeAfterChoice: true);
            pendingLevelUpMelee = null;
            return new(continued.State,
                (continued.Message ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries));
        }
    }

    EpisodeTwoMoveResult FinishGeneratedFloorMelee(RecoveredEpisodeTwoStartWorld stagedWorld, ItemStore items,
        byte objectIndex, ushort actorHandle, bool killed, string? deathMessage, List<string> initialMessages,
        bool resumeAfterChoice, bool allowCapturedLevelTwentyFirstMove = false,
        bool allowCapturedLevelTwentySecondFrontier = false, bool allowCapturedLevelTwentyThirdFrontier = false,
        bool allowCapturedLevelTwentyFourthFrontier = false, bool allowCapturedLevelTwentyFifthFrontier = false,
        bool allowCapturedLevelTwentySixthFrontier = false, bool allowCapturedLevelTwentySeventhFrontier = false,
        bool allowCapturedLevelTwentyTenthFrontier = false, bool allowCapturedLevelTwentyEleventhFrontier = false,
        bool allowCapturedLevelTwentyArrivalAction9 = false, bool preserveLevelTwentyArrivalSpecies24Target = false)
    {
        byte[] data = stagedWorld.Player.Data;
        byte[]? mapObject = objectIndex == 0 ? null : stagedWorld.MapObjects[objectIndex];
        byte[] actor = items.Record(actorHandle);
        if (killed)
        {
            if (mapObject is null)
                throw new NotSupportedException("C2 level-twenty lethal creature collision is not recovered.");
            ushort loot = Word(actor, 8);
            ushort mapHandle = Word(data, 0x4a66 + objectIndex * 2);
            byte[] nativeMapObject = items.Record(mapHandle);
            ushort floorList = Word(nativeMapObject, 2);
            if (loot != 0)
            {
                if (floorList == 0) ItemStore.Put(nativeMapObject, 2, loot);
                else _ = items.MergeOrdinaryInventories(floorList, loot);
                ItemStore.Put(actor, 8, (ushort)0);
            }
            RemoveScheduledActor(items, data, actorHandle);
            items.Free(actorHandle);
            var mapObjects = stagedWorld.MapObjects.ToDictionary();
            if (loot == 0 && floorList == 0)
            {
                var objectHandles = stagedWorld.ObjectHandles.ToDictionary();
                mapObjects.Remove(objectIndex);
                objectHandles.Remove(objectIndex);
                ItemStore.Put(data, 0x4a66 + objectIndex * 2, (ushort)0);
                int targetCell = 0x0cf2 + (actor[22] * 64 + actor[23]) * 3;
                data[targetCell + 2] = 0;
                ItemStore.Put(nativeMapObject, 0, Word(data, 0x4a66));
                ItemStore.Put(data, 0x4a66, mapHandle);
                stagedWorld = stagedWorld with { MapObjects = mapObjects, ObjectHandles = objectHandles };
            }
            else
            {
                ItemStore.Put(nativeMapObject, 0, (ushort)0);
                mapObjects[objectIndex] = nativeMapObject;
                stagedWorld = stagedWorld with { MapObjects = mapObjects };
            }
        }
        var expiryMessages = new List<string>();
        byte[] calendar = data.AsSpan(0x4d5b, 5).ToArray();
        ushort elapsed = ActionCostRules.ScaleRatio(50, Word(data, 0x4E1C), Word(data, 0x4E1A));
        ushort effectTicks = EffectHours(data, elapsed);
        var actorMessages = new List<string>();
        bool actorsAdvanced = false;
        void AdvanceActors()
        {
            if (!RunGeneratedFloorActors(data, stagedWorld, items, ReadScheduledActors(data, items),
                    new(data[0x4e23], data[0x4e22]), actorMessages, out _,
                    allowCapturedLevelTwentyFirstMove: allowCapturedLevelTwentyFirstMove,
                    allowCapturedLevelTwentySecondFrontier: allowCapturedLevelTwentySecondFrontier,
                    allowCapturedLevelTwentyThirdFrontier: allowCapturedLevelTwentyThirdFrontier,
                    allowCapturedLevelTwentyFourthFrontier: allowCapturedLevelTwentyFourthFrontier,
                    allowCapturedLevelTwentyFifthFrontier: allowCapturedLevelTwentyFifthFrontier,
                    allowCapturedLevelTwentySixthFrontier: allowCapturedLevelTwentySixthFrontier,
                    allowCapturedLevelTwentySeventhFrontier: allowCapturedLevelTwentySeventhFrontier,
                    allowCapturedLevelTwentyTenthFrontier: allowCapturedLevelTwentyTenthFrontier,
                    allowCapturedLevelTwentyEleventhFrontier: allowCapturedLevelTwentyEleventhFrontier,
                    allowCapturedLevelTwentyArrivalAction9: allowCapturedLevelTwentyArrivalAction9,
                    preserveLevelTwentyArrivalSpecies24Target: preserveLevelTwentyArrivalSpecies24Target))
                throw new NotSupportedException("C2 generated-floor melee reached an unrecovered scheduled actor turn.");
            actorsAdvanced = true;
        }
        // Native runs the due actor turns before the day-rollover poison tick, so the scorpion's inserted
        // type32 poison is expanded in the same boundary that ends the melee turn.
        bool deferCalendarForPoisonActors = Word(data, 0x0096) == 5 && Word(data, 0x040c) != 0;
        Action<ushort>? advanceTimedEffects = deferCalendarForPoisonActors ? days =>
        {
            TimedDamageQueue.RequireSupported(data, items, 0x040c, 0x040c);
            TimedDamageQueue.Advance(data, items, 0x040c, days,
                effect => EpisodeTwoCreatureAttackActions.ApplyTimedPoisonGas(data, image, effect));
        } : null;
        if (deferCalendarForPoisonActors)
        {
            if (elapsed != 0) data[0x4e2e] = 0;
            AdvanceCalendar(data, elapsed, dayEffectExpired: expiryMessages.Add,
                advancePlayerExpiry: days =>
                {
                    AdvanceActors();
                    if (data[0x4FCE] == 4 || Word(data, 0x040E) != 0 || Word(data, 0x425A) != 0 ||
                        Word(data, 0x4EE6) != 0 || Word(data, 0x023A) != 0)
                        throw new NotSupportedException("C2 melee poison day rollover after a lethal actor turn or a new queued action is not recovered.");
                    expiryMessages.AddRange(PlayerExpiryQueue.AdvanceEpisodeTwo(data, items, days, Carries(items, 9, 8)));
                }, advanceTimedEffects: advanceTimedEffects);
        }
        else
        {
            AdvanceCalendar(data, elapsed, expiryMessages.Add);
            if (elapsed != 0) data[0x4e2e] = 0;
        }
        if (!actorsAdvanced) AdvanceActors();
        // Native gate summons add actors before the scheduler's second roster scan.
        if (((allowCapturedLevelTwentySeventhFrontier || allowCapturedLevelTwentyArrivalAction9) &&
             actorMessages.Any(message => message.EndsWith("opens a gate!", StringComparison.Ordinal))) &&
            !RunGeneratedFloorActors(data, stagedWorld, items, ReadScheduledActors(data, items),
                new(data[0x4e23], data[0x4e22]), actorMessages, out _,
                allowCapturedLevelTwentyFirstMove: allowCapturedLevelTwentyFirstMove,
                allowCapturedLevelTwentySecondFrontier: allowCapturedLevelTwentySecondFrontier,
                allowCapturedLevelTwentyThirdFrontier: allowCapturedLevelTwentyThirdFrontier,
                allowCapturedLevelTwentyFourthFrontier: allowCapturedLevelTwentyFourthFrontier,
                allowCapturedLevelTwentyFifthFrontier: allowCapturedLevelTwentyFifthFrontier,
                allowCapturedLevelTwentySixthFrontier: allowCapturedLevelTwentySixthFrontier,
                allowCapturedLevelTwentySeventhFrontier: allowCapturedLevelTwentySeventhFrontier,
                allowCapturedLevelTwentyArrivalAction9: allowCapturedLevelTwentyArrivalAction9,
                preserveLevelTwentyArrivalSpecies24Target: preserveLevelTwentyArrivalSpecies24Target))
            throw new NotSupportedException("C2 level-twenty gate-summon roster rescan reached an unrecovered actor turn.");
        if (data[0x4fce] == 4) calendar.CopyTo(data.AsSpan(0x4d5b));
        AdvanceGeneratedCreatureEffects(data, items, effectTicks);
        stagedWorld = stagedWorld with
        {
            Player = stagedWorld.Player with { Items = items.Records.ToDictionary(pair => pair.Key, pair => pair.Value) }
        };
        world = stagedWorld;
        generatedFloorNextHandle = items.NextHandle;
        IEnumerable<string> messages = resumeAfterChoice
            ? initialMessages.Concat(deathMessage is null ? [] : [deathMessage]).Concat(expiryMessages).Concat(actorMessages)
            : expiryMessages.Concat(initialMessages).Concat(deathMessage is null ? [] : [deathMessage]).Concat(actorMessages);
        string message = string.Join("\n", messages);
        return new(false, ReadState(), message.Length == 0 ? null : message);
    }

    void AlertGeneratedActors(byte[] data, ItemStore items, byte[] actor)
    {
        bool linked = actor[0] != 16 && (actor[27] & 3) == 2;
        byte? group = null, species = null;
        if (actor[0] == 16 && actor[1] == 0x88 || actor[0] != 16 && (actor[27] & 1) == 0 && !linked)
            (group, species) = (actor[0], actor[1]);
        ushort rosterHandle = Word(data, 0x4fd2);
        if (rosterHandle == 0) throw new NotSupportedException("C2 linked-hostility alert has no recovered actor roster.");
        byte[] roster = items.Record(rosterHandle);
        ushort count = Word(roster, 0);
        if (roster.Length < 4 + count * 2 || count > Word(roster, 2))
            throw new InvalidDataException("C2 linked-hostility actor roster is invalid.");
        var origin = new MapPosition(actor[23], actor[22]);
        for (int index = 0; index < count; index++)
        {
            byte[] other = items.Record(Word(roster, 4 + index * 2));
            if (linked ? (other[27] & 2) == 0 :
                group is { } g && other[0] != g || species is { } s && other[1] != s)
                continue;
            if (!linked && !VisibilityRules.HasLineOfSight(new(other[23], other[22]), origin, point =>
                    (terrainDefinitions[0xf6 + data[0xcf2 + (point.Y * 64 + point.X) * 3] * 4] & 0x40) == 0))
                continue;
            other[10] |= 5;
            other[24] = data[0x4e22];
            other[25] = data[0x4e23];
        }
    }

    EpisodeTwoMoveResult SearchGeneratedDungeonFloor(ushort? elapsedOverride = null)
    {
        RecoveredEpisodeTwoStartWorld stagedWorld = CloneWorld(world);
        byte[] data = stagedWorld.Player.Data;
        var items = new ItemStore(stagedWorld, image);
        if (generatedFloorNextHandle is ushort nextHandle) items.RestoreNextHandle(nextHandle);
        var actorTarget = new MapPosition(data[0x4e23], data[0x4e22]);
        var messages = new List<string>();
        ushort elapsed = elapsedOverride ?? ActionCostRules.ScaleRatio(600, Word(data, 0x4e1c), Word(data, 0x4e1a));
        bool interrupted = false;
        Action<ushort>? advanceDayList = (capturedLevelSixFreshEntry || capturedLevelSixSearchFollowupsRemaining > 0) && Word(data, 0x0096) == 6 ? days =>
        {
            ushort remaining = Word(data, 0x4ee6), parameter = Word(data, 0x4eea);
            if (days != 1 || Word(data, 0x4ee8) != 0x90 || Word(data, 0x4eec) != 0 || Word(data, 0x4eee) != 0)
                throw new NotSupportedException("C2 level-six Search reached an unrecovered day-list event.");
            if (parameter == 1 && remaining is >= 2 and <= 10)
            {
                ItemStore.Put(data, 0x4ee6, checked((ushort)(remaining - 1)));
                return;
            }
            if (remaining != 1 || parameter is not (0 or 1))
                throw new NotSupportedException("C2 level-six Search reached an unrecovered day-list event.");
            ItemStore.Put(data, 0x4ee6, 0);
            byte[][] actors = ReadScheduledActors(data, items);
            if (!actors.Any(actor => actor[1] == 0x13) || !actors.Any(actor => actor[1] == 0x88)) return;
            if (Word(data, 0x038c) == 0) messages.Add(OriginalTextRecovery.Read(image, parameter == 0 ? (ushort)0x39d : (ushort)0x39e));
            ItemStore.Put(data, 0x4ee6, 10);
            ItemStore.Put(data, 0x4eea, (ushort)(parameter + 1));
        } : null;
        Action<ushort>? advanceTimedEffects = Word(data, 0x040c) != 0 ? days =>
        {
            TimedDamageQueue.RequireSupported(data, items, 0x040c, 0x040c);
            TimedDamageQueue.Advance(data, items, 0x040c, days,
                effect => EpisodeTwoCreatureAttackActions.ApplyTimedPoisonGas(data, image, effect));
        } : null;
        for (int advanced = 0; advanced < elapsed; advanced += 50)
        {
            ushort step = (ushort)Math.Min(50, elapsed - advanced);
            ushort effectTicks = EffectHours(data, step);
            byte[] calendar = data.AsSpan(0x4d5a, 5).ToArray();
            AdvanceCalendar(data, step, messages.Add, advanceDayList: advanceDayList,
                advanceMonth: () => AdvanceMonthlyCreatureHealth(data, items), advanceTimedEffects: advanceTimedEffects);
            if (!RunGeneratedFloorActors(data, stagedWorld, items, ReadScheduledActors(data, items), actorTarget, messages,
                    out bool actorActive, allowCapturedSpecies77: capturedLevelTenFloor))
                throw new NotSupportedException("C2 generated-floor Search reached an unrecovered scheduled actor turn.");
            AdvanceGeneratedCreatureEffects(data, items, effectTicks);
            if (data[0x4fce] == 4)
            {
                calendar.CopyTo(data.AsSpan(0x4d5a));
                messages.Add(OriginalTextRecovery.Read(image, 0x27f));
                interrupted = true;
                break;
            }
            if (actorActive || HasNearbyScheduledCreature(data, stagedWorld))
            {
                messages.Add(OriginalTextRecovery.Read(image, 0x27f));
                interrupted = true;
                break;
            }
        }

        if (interrupted)
        {
            stagedWorld = stagedWorld with
            {
                Player = stagedWorld.Player with { Items = items.Records.ToDictionary(pair => pair.Key, pair => pair.Value) }
            };
            world = stagedWorld;
            if (generatedFloorNextHandle is not null) generatedFloorNextHandle = items.NextHandle;
            return new(true, ReadState(), string.Join("\n", messages));
        }

        int y = data[0x4e22], x = data[0x4e23];
        int top = y == 0 ? 0 : y - 1, left = x == 0 ? 0 : x - 1;
        int rows = y == 0 || y >= stagedWorld.Height - 1 ? 2 : 3;
        int columns = x == 0 || x >= stagedWorld.Width - 1 ? 2 : 3;
        int chance = unchecked((sbyte)data[0x4df3]) / 2 + 40;
        for (int row = 0; row < rows; row++)
        for (int column = 0; column < columns; column++)
        {
            int cell = 0x0cf2 + ((top + row) * 64 + left + column) * 3;
            bool hiddenCategory = tileCategories[data[cell]] == 11 && (data[cell + 1] & 0x10) != 0;
            if (hiddenCategory)
            {
                RandomStep roll = EpisodeTwoRandomRules.Next(ItemStore.Read32(data, 0x4fca), 100);
                ItemStore.Put32(data, 0x4fca, roll.State);
                if (roll.Value < chance)
                {
                    data[cell + 1] &= 0xef;
                    messages.Add(OriginalTextRecovery.Read(image, 0x23b));
                }
                continue;
            }
            if (data[cell] != 0x19) continue;
            RandomStep tileRoll = EpisodeTwoRandomRules.Next(ItemStore.Read32(data, 0x4fca), 100);
            ItemStore.Put32(data, 0x4fca, tileRoll.State);
            if (tileRoll.Value >= chance) continue;
            data[cell] = 0x10;
            messages.Add(OriginalTextRecovery.Read(image, 0x23c));
        }

        stagedWorld = stagedWorld with
        {
            Player = stagedWorld.Player with { Items = items.Records.ToDictionary(pair => pair.Key, pair => pair.Value) }
        };
        world = stagedWorld;
        if (generatedFloorNextHandle is not null) generatedFloorNextHandle = items.NextHandle;
        return new(true, ReadState(), messages.Count == 0 ? null : string.Join("\n", messages));
    }

    static ushort EffectHours(ReadOnlySpan<byte> data, ushort elapsed) =>
        checked((ushort)((data[0x4d5d] + (data[0x4d5e] + elapsed) / 10) / 5));

    void AdvanceGeneratedCreatureEffects(byte[] data, ItemStore items, ushort hours)
    {
        if (hours == 0 || ItemStore.Word(data, 0x40e) == 0) return;
        TimedDamageQueue.RequireSupported(data, items, 0x40e, 0x40e);
        TimedDamageQueue.Advance(data, items, 0x40e, hours,
            effect => EpisodeTwoCreatureAttackActions.ApplyTimedPoisonGas(data, image, effect));
    }

    static bool HasNearbyScheduledCreature(byte[] data, RecoveredEpisodeTwoStartWorld stagedWorld)
    {
        int x = data[0x4e23], y = data[0x4e22], radius = Word(data, 0x4e26);
        int left = Math.Max(0, x - radius), right = Math.Min(stagedWorld.Width, x + radius + 1);
        int top = Math.Max(0, y - radius), bottom = Math.Min(stagedWorld.Height, y + radius + 1);
        for (int row = top; row < bottom; row++)
        for (int column = left; column < right; column++)
        {
            int cell = 0x0cf2 + (row * 64 + column) * 3;
            byte index = data[cell + 2];
            if (index == 0) continue;
            if (!stagedWorld.ObjectHandles.TryGetValue(index, out ushort handle) ||
                Word(data, 0x4a66 + index * 2) != handle ||
                !stagedWorld.MapObjects.TryGetValue(index, out byte[]? mapObject))
                throw new NotSupportedException("C2 Search interrupt check reached an unresolved nearby map object.");
            if (Word(mapObject, 0) != 0) return true;
        }
        return false;
    }

    EpisodeTwoMoveResult MoveGeneratedDungeonStair(ushort action)
    {
        EpisodeTwoStairConnection connection = EpisodeTwoGeneratedStairRules.FindConnection(world.Player.Data, action)
            ?? throw new NotSupportedException("C2 generated-level climb actions require the matching recorded stair and connection.");
        byte[] data = world.Player.Data;
        bool capturedLevelNineteenToTwenty = connection.DestinationLevel == 20 && Word(data, 0x0096) == 19 &&
            action == 10 && Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0, 0x6000))) ==
                "a1e8b66d562415597f565f8207fc103e7116474cce0df7247e7871064ef891a6" &&
            HashWorldHeap(world) == "983cf8ea510e09c2615a92c842c2f222e02da158b5bf8c8c98c330cc72a585d2" &&
            generatedFloorNextHandle == 0x6d68;
        bool completeObjectTable = world.MapObjects.Count == world.ObjectHandles.Count && world.MapObjects.All(pair =>
            world.ObjectHandles.TryGetValue(pair.Key, out ushort handle) && Word(data, 0x4a66 + pair.Key * 2) == handle &&
            world.Player.Items.TryGetValue(handle, out byte[]? record) && record.AsSpan().SequenceEqual(pair.Value)) &&
            world.ObjectHandles.Count == Enumerable.Range(1, byte.MaxValue).Count(index => Word(data, 0x4a66 + index * 2) != 0);
        bool capturedLevelSixAlternateSeedEntry = connection.DestinationLevel == 6 && Word(data, 0x0096) == 5 &&
            Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0, 0x6000))) == "e6b3deba6c8faa5decb163cdc6c4acf3b9e7771451a751b021ac7017f769834e" &&
            HashWorldHeap(world) == "83a59e217db1497d0a55f4655d515f3b5ea94a952942fddd7db098ab0961129c" &&
            generatedFloorNextHandle == 0x6106 && completeObjectTable;
        bool capturedLevelSevenCaches = new (ushort Handle, string Hash)[]
        {
            (0xa002, "423851ee28cb09c3092fcc41fceb46b8e8bfd734f83ff402c992b61570facdff"),
            (0xa004, "c1e860aa00ce33ca41a1901a0ba572f8f823066ca67bc0e4388cbd66628a3692"),
            (0xa006, "768d167c550bbc0065e39db0f7430310e276b6452944fbf95572029bbc66789d")
        }.All(expected => generatedFloorCaches.TryGetValue(expected.Handle, out byte[]? cache) &&
            Convert.ToHexStringLower(SHA256.HashData(cache)) == expected.Hash);
        bool capturedLevelSevenEntry = connection.DestinationLevel == 7 && Word(data, 0x0096) == 6 &&
            Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0, 0x6000))) == "8cbdd772bd7ead6d60c250bd7f508f271fdb105f3d650c427b535ea87f6007a1" &&
            HashWorldHeap(world) == "3378a39d3dc838c60d5dc89007f8bee434f1cb6b3659d132d3247480965409e6" &&
            completeObjectTable && capturedLevelSevenCaches;
        bool capturedLevelSevenSouthwestEntry = connection.DestinationLevel == 7 && Word(data, 0x0096) == 6 &&
            Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0, 0x6000))) == "97bd2cc153a5c626b809ed37fc04b45e560ee810a6ad7efef20f2540ae40705a" &&
            HashWorldHeap(world) == "781f454b1867d1441de509427de993e0d500259f9d37c2a6d02a2c73407ffbec" &&
            completeObjectTable && capturedLevelSevenCaches;
        bool capturedLevelSevenReentry = connection.DestinationLevel == 7 && Word(data, 0x0096) == 6 &&
            Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0, 0x6000))) == "82c2a26f8a219145e0e4ce9409e7b5cd25badb001b29d419b3ad1fac47f93a74" &&
            HashWorldHeap(world) == "20ed1dbd434d8de0e21a7b5e030513528eb377fc94e42269b91351e9fa0330a6" &&
            completeObjectTable && capturedLevelSevenCaches && generatedFloorCaches.TryGetValue(0xa00a, out byte[]? levelSevenCache) &&
            Convert.ToHexStringLower(SHA256.HashData(levelSevenCache)) == "a56cb46b94eaa286d0100afd3f69652ef42abb8043cba3ee192650304de227d0";
        bool capturedSouthwestStairReentry = connection.DestinationLevel == 7 && Word(data, 0x0096) == 6 && action == 10 &&
            Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0, 0x6000))) == "03455714c80ccc9be4a431d7484e0d993135f8554615c006ede400bffca72ef1" &&
            HashWorldHeap(world) == "f8f0efb5aedbef7239941e5d40aedc4d728a2dfc258d7be36ad659a4a799a245" &&
            generatedFloorNextHandle == 0x63e6 && completeObjectTable && capturedLevelSevenCaches &&
            generatedFloorCaches.TryGetValue(0xa00a, out byte[]? southwestLevelSevenCache) &&
            Convert.ToHexStringLower(SHA256.HashData(southwestLevelSevenCache)) == "451e96a7b7e389b9b464985932235bce8d3d457e9358482a05c7992898124808";
        bool capturedLevelSevenReturn = connection.DestinationLevel == 6 && Word(data, 0x0096) == 7 &&
            Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0, 0x6000))) == "ca6c1e7acfd32f2b375945753787f85c476015e4fd949ff675cf783767e3caa0" &&
            HashWorldHeap(world) == "82b3b00a0bc1e4c09aa357bd5cf28d57f6b39e44477423e03195d972821d2942" &&
            completeObjectTable && capturedLevelSevenCaches && generatedFloorCaches.TryGetValue(0xa008, out byte[]? levelSixCache) &&
            Convert.ToHexStringLower(SHA256.HashData(levelSixCache)) == "a0edc41f0e42e49c037154acd530a5da523bba2cbea5cc8a7f281c5f53bd8dd2";
        bool capturedLevelSevenSouthwestReturn = connection.DestinationLevel == 6 && Word(data, 0x0096) == 7 &&
            Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0, 0x6000))) == "60014b695767bef0f7490ff6fe31c723db65856f609ecc48f137ee1e41898d3f" &&
            HashWorldHeap(world) == "e62698f40781c4e4233eb3d7a79ebdeb724413cbe0c2acd74ff88a659d2a5483" &&
            generatedFloorNextHandle == 0x6338 && completeObjectTable && capturedLevelSevenCaches &&
            generatedFloorCaches.TryGetValue(0xa008, out byte[]? southwestLevelSixCache) &&
            Convert.ToHexStringLower(SHA256.HashData(southwestLevelSixCache)) == "b73e4d906bc44468b379c3ee15b91786c3c1264a42d961abae1ce1f38d338e00";
        bool capturedLevelEightEntry = connection.DestinationLevel == 8 && Word(data, 0x0096) == 7 &&
            Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0, 0x6000))) == "40b154e473219269e0ab5eb81314c20b7283a8d114319f8f24dfb1e9d8a019df" &&
            HashWorldHeap(world) == "b7e07231e90b1504a9f5b162eb10bd9e86e412885c22e118d7e0e377c6bce96f" &&
            completeObjectTable && capturedLevelSevenCaches;
        bool capturedLevelNineDescent = connection.DestinationLevel == 9 && Word(data, 0x0096) == 8 &&
            Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0, 0x6000))) == "e82f0bf3f71488bd24bd07007730b9017774536a04e0b9e127d62981839a30c5" &&
            HashWorldHeap(world) == "3d37039989cd29694074b91c271aa0c59f13fa3ca04ad06cbee539f150f94b41" && completeObjectTable &&
            new (ushort Handle, string Hash)[]
            {
                (0xa000, "e1a9f432044907554a95631a1fb170e84a846399efb0f1350ba7a1ff0de1de00"),
                (0xa002, "423851ee28cb09c3092fcc41fceb46b8e8bfd734f83ff402c992b61570facdff"),
                (0xa004, "c1e860aa00ce33ca41a1901a0ba572f8f823066ca67bc0e4388cbd66628a3692"),
                (0xa006, "768d167c550bbc0065e39db0f7430310e276b6452944fbf95572029bbc66789d"),
                (0xa008, "a0edc41f0e42e49c037154acd530a5da523bba2cbea5cc8a7f281c5f53bd8dd2"),
                (0xa00a, "7e4fc1383218ad944f04b6ea5863d3476e708713b4027082bd023671723da7fb")
            }.All(expected => generatedFloorCaches.TryGetValue(expected.Handle, out byte[]? cache) &&
                Convert.ToHexStringLower(SHA256.HashData(cache)) == expected.Hash);
        bool capturedLevelNineToTen = connection.DestinationLevel == 10 && Word(data, 0x0096) == 9 &&
            Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0, 0x6000))) == "63156175776f6b94539e3d49971f9cf39080af01792315b002d4f72f7290b64b" &&
            HashWorldHeap(world) == "84d38bd39fa850d1c79a3318e81410482cde800996776cd848503491fbc71951" && completeObjectTable &&
            new (ushort Handle, string Hash)[]
            {
                (0xa000, "e1a9f432044907554a95631a1fb170e84a846399efb0f1350ba7a1ff0de1de00"),
                (0xa002, "423851ee28cb09c3092fcc41fceb46b8e8bfd734f83ff402c992b61570facdff"),
                (0xa004, "c1e860aa00ce33ca41a1901a0ba572f8f823066ca67bc0e4388cbd66628a3692"),
                (0xa006, "768d167c550bbc0065e39db0f7430310e276b6452944fbf95572029bbc66789d"),
                (0xa008, "a0edc41f0e42e49c037154acd530a5da523bba2cbea5cc8a7f281c5f53bd8dd2"),
                (0xa00a, "7e4fc1383218ad944f04b6ea5863d3476e708713b4027082bd023671723da7fb"),
                (0xa00c, "67be1e4894a2bccffa516af7d387c3442e084d28188b56cb69414ef43dcbc579")
            }.All(expected => generatedFloorCaches.TryGetValue(expected.Handle, out byte[]? cache) &&
                Convert.ToHexStringLower(SHA256.HashData(cache)) == expected.Hash);
        bool capturedLevelTenToEleven = connection.DestinationLevel == 11 && Word(data, 0x0096) == 10 &&
            Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0, 0x6000))) == "1126a56e49bd261d6d41bad22efce4b27992a6c131bfea4b65e562fff4127d94" &&
            HashWorldHeap(world) == "691808197ae6f77bcaf0eedf61ff7e0486f7f82f1f216bd9999dc01079268b18" && completeObjectTable &&
            new (ushort Handle, string Hash)[]
            {
                (0xa000, "e1a9f432044907554a95631a1fb170e84a846399efb0f1350ba7a1ff0de1de00"),
                (0xa002, "423851ee28cb09c3092fcc41fceb46b8e8bfd734f83ff402c992b61570facdff"),
                (0xa004, "c1e860aa00ce33ca41a1901a0ba572f8f823066ca67bc0e4388cbd66628a3692"),
                (0xa006, "768d167c550bbc0065e39db0f7430310e276b6452944fbf95572029bbc66789d"),
                (0xa008, "a0edc41f0e42e49c037154acd530a5da523bba2cbea5cc8a7f281c5f53bd8dd2"),
                (0xa00a, "7e4fc1383218ad944f04b6ea5863d3476e708713b4027082bd023671723da7fb"),
                (0xa00c, "67be1e4894a2bccffa516af7d387c3442e084d28188b56cb69414ef43dcbc579"),
                (0xa00e, "ec63b356e64d7b88ecca72fcb82414d02e9223990cecbf4e5642efc8b14f61ef")
            }.All(expected => generatedFloorCaches.TryGetValue(expected.Handle, out byte[]? cache) &&
                Convert.ToHexStringLower(SHA256.HashData(cache)) == expected.Hash);
        bool capturedLevelElevenToTwelve = connection.DestinationLevel == 12 &&
            IsCapturedLevelElevenToTwelveSource() && completeObjectTable;
        bool capturedLevelTwelveToThirteen = connection.DestinationLevel == 13 &&
            Word(data, 0x0096) == 12 && Array.IndexOf(CapturedLevelTwelveRouteStates,
                Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0, 0x6000))) + ":" + HashWorldHeap(world)) == 39 &&
            completeObjectTable;
        bool capturedLevelElevenToTen = connection.DestinationLevel == 10 && Word(data, 0x0096) == 11 &&
            capturedLevelElevenFirstMove &&
            capturedLevelElevenDataSha256 == Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0, 0xD000))) &&
            capturedLevelElevenHeapSha256 == HashWorldHeap(world);
        bool capturedLevelTenReturnToEleven = connection.DestinationLevel == 11 && Word(data, 0x0096) == 10 &&
            capturedLevelTenReturnDown && capturedLevelTenReturnDataSha256 ==
                Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0, 0xD000))) &&
            capturedLevelTenReturnHeapSha256 == HashWorldHeap(world);
        if (connection.DestinationLevel is < 3 or > 6 && !capturedLevelSevenEntry && !capturedLevelSevenSouthwestEntry && !capturedLevelSevenReentry && !capturedSouthwestStairReentry &&
            !capturedLevelEightEntry && !capturedLevelNineDescent && !capturedLevelNineToTen && !capturedLevelTenToEleven &&
            !capturedLevelElevenToTen && !capturedLevelTenReturnToEleven && !capturedLevelElevenToTwelve &&
            !capturedLevelTwelveToThirteen && !capturedLevelNineteenToTwenty)
            throw new NotSupportedException($"C2 generated-level stair transition {Word(data, 0x0096)} to {connection.DestinationLevel} is not recovered; data {Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0, 0x6000)))}, heap {HashWorldHeap(world)}, complete map objects {completeObjectTable}.");
        if (connection.DestinationLevel == 6 && Word(data, 0x0096) == 5 &&
            !capturedLevelSixAlternateSeedEntry &&
            (Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0, 0x6000))) !=
                 "3796ded5ea7cd8b7bb2482fa580e8cb28cdff6b78fe8c749abac8cbe83b7069b" ||
             HashWorldHeap(world) != "c288bbbef2705adc14b69a4d41b7d01cec050a17a57fa129e89b0985114e286d" ||
             !completeObjectTable))
            throw new NotSupportedException("C2 level-six stair entry is recovered only for the captured level-five source state and complete map-object table.");
        if (connection.DestinationLevel == 6 && Word(data, 0x0096) == 7 && !capturedLevelSevenReturn && !capturedLevelSevenSouthwestReturn)
            throw new NotSupportedException("C2 level-seven up-stair return is recovered only for its captured floor and matching level-six cache.");
        EpisodeTwoMoveResult result = MoveGeneratedDungeonFloorToLevel(CloneWorld(world), connection.DestinationLevel,
            connection.DestinationEntry, capturedLevelTenToEleven || capturedLevelNineteenToTwenty ? ItemStore.Read32(data, 0x4f60) :
            capturedLevelElevenToTwelve || capturedLevelTwelveToThirteen ? 0xee87675e : null,
            [], actionAlreadyAdvanced: false, stairTransition: true,
            capturedSouthwestReturn: capturedLevelSevenSouthwestReturn);
        if (capturedLevelSevenEntry || capturedLevelSevenSouthwestEntry || capturedLevelSevenReentry || capturedSouthwestStairReentry)
        {
            capturedLevelSevenFloor = true;
            capturedLevelSixFloor = false;
        }
        else if (capturedLevelSevenReturn || capturedLevelSevenSouthwestReturn)
        {
            capturedLevelSevenFloor = false;
            capturedLevelSixFloor = true;
        }
        else if (connection.DestinationLevel == 6 && Word(data, 0x0096) == 5)
        {
            capturedLevelSixFloor = false;
            capturedLevelSixFreshEntry = true;
            capturedLevelSixFreshDataSha256 = Convert.ToHexStringLower(SHA256.HashData(world.Player.Data.AsSpan(0, 0x6000)));
            capturedLevelSixFreshHeapSha256 = HashWorldHeap(world);
            capturedLevelSixFreshFollowupDataSha256 = null;
            capturedLevelSixFreshFollowupHeapSha256 = null;
            capturedLevelSixFreshThirdDataSha256 = null;
            capturedLevelSixFreshThirdHeapSha256 = null;
            capturedLevelSixFreshFourthDataSha256 = null;
            capturedLevelSixFreshFourthHeapSha256 = null;
            capturedLevelSixFreshFifthDataSha256 = null;
            capturedLevelSixFreshFifthHeapSha256 = null;
            capturedLevelSixFreshSixthDataSha256 = null;
            capturedLevelSixFreshSixthHeapSha256 = null;
            capturedLevelSixFreshSeventhDataSha256 = null;
            capturedLevelSixFreshSeventhHeapSha256 = null;
            capturedLevelSixFreshEighthDataSha256 = null;
            capturedLevelSixFreshEighthHeapSha256 = null;
            capturedLevelSixFreshNinthDataSha256 = null;
            capturedLevelSixFreshNinthHeapSha256 = null;
            capturedLevelSixFreshTenthDataSha256 = null;
            capturedLevelSixFreshTenthHeapSha256 = null;
            capturedLevelSixFreshEleventhDataSha256 = null;
            capturedLevelSixFreshEleventhHeapSha256 = null;
            capturedLevelSixFreshTwelfthDataSha256 = null;
            capturedLevelSixFreshTwelfthHeapSha256 = null;
            capturedLevelSixFreshThirteenthDataSha256 = null;
            capturedLevelSixFreshThirteenthHeapSha256 = null;
            capturedLevelSixFreshFourteenthDataSha256 = null;
            capturedLevelSixFreshFourteenthHeapSha256 = null;
            capturedLevelSixFreshFifteenthDataSha256 = null;
            capturedLevelSixFreshFifteenthHeapSha256 = null;
            capturedLevelSixFreshSixteenthDataSha256 = null;
            capturedLevelSixFreshSixteenthHeapSha256 = null;
            capturedLevelSixFreshSeventeenthDataSha256 = null;
            capturedLevelSixFreshSeventeenthHeapSha256 = null;
            capturedLevelSixFreshEighteenthDataSha256 = null;
            capturedLevelSixFreshEighteenthHeapSha256 = null;
            capturedLevelSixFreshBumpDataSha256 = null;
            capturedLevelSixFreshBumpHeapSha256 = null;
        }
        else if (Word(data, 0x0096) == 6)
        {
            capturedLevelSixFreshEntry = false;
        }
        else if (Word(data, 0x0096) == 6 && connection.DestinationLevel == 5)
            capturedLevelSixFloor = false;
        else if (capturedLevelEightEntry)
            capturedLevelEightFloor = true;
        else if (capturedLevelNineDescent)
        {
            capturedLevelNineFloor = true;
            CaptureLevelNineMovementSource();
        }
        else if (capturedLevelNineToTen)
        {
            capturedLevelTenFloor = true;
            CaptureLevelTenMovementSource();
        }
        else if (capturedLevelTenToEleven)
        {
            capturedLevelTenFloor = false;
            capturedLevelElevenFirstMove = true;
            capturedLevelElevenDataSha256 = Convert.ToHexStringLower(SHA256.HashData(world.Player.Data.AsSpan(0, 0xD000)));
            capturedLevelElevenHeapSha256 = HashWorldHeap(world);
        }
        else if (capturedLevelElevenToTen)
        {
            capturedLevelElevenFirstMove = false;
            capturedLevelElevenDataSha256 = null;
            capturedLevelElevenHeapSha256 = null;
            capturedLevelTenFloor = true;
            CaptureLevelTenMovementSource();
            capturedLevelTenReturnDown = true;
            capturedLevelTenReturnDataSha256 = Convert.ToHexStringLower(SHA256.HashData(world.Player.Data.AsSpan(0, 0xD000)));
            capturedLevelTenReturnHeapSha256 = HashWorldHeap(world);
        }
        else if (capturedLevelTenReturnToEleven)
        {
            capturedLevelTenFloor = false;
            capturedLevelTenReturnDown = false;
            capturedLevelTenReturnDataSha256 = null;
            capturedLevelTenReturnHeapSha256 = null;
            capturedLevelElevenFirstMove = true;
            capturedLevelElevenDataSha256 = Convert.ToHexStringLower(SHA256.HashData(world.Player.Data.AsSpan(0, 0xD000)));
            capturedLevelElevenHeapSha256 = HashWorldHeap(world);
        }
        return result;
    }

    bool IsCapturedLevelElevenToTwelveSource()
    {
        byte[] data = world.Player.Data;
        if (Word(data, 0x0096) != 11 ||
            Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0, 0x6000))) !=
                "3546c4a109fee36612c289b5b24cace95caaf00e1c339e5e3a0ec67c64fd5cad" ||
            HashWorldHeap(world) != "444d408af70a799f37e2165b883d6fa3d0b45d871cc67c646201185c34b89e2a" ||
            generatedFloorNextHandle != 0x6608 || generatedFloorCaches.Count != 9)
            return false;
        return new (ushort Handle, string Hash)[]
        {
            (0xa000, "e1a9f432044907554a95631a1fb170e84a846399efb0f1350ba7a1ff0de1de00"),
            (0xa002, "423851ee28cb09c3092fcc41fceb46b8e8bfd734f83ff402c992b61570facdff"),
            (0xa004, "c1e860aa00ce33ca41a1901a0ba572f8f823066ca67bc0e4388cbd66628a3692"),
            (0xa006, "768d167c550bbc0065e39db0f7430310e276b6452944fbf95572029bbc66789d"),
            (0xa008, "a0edc41f0e42e49c037154acd530a5da523bba2cbea5cc8a7f281c5f53bd8dd2"),
            (0xa00a, "7e4fc1383218ad944f04b6ea5863d3476e708713b4027082bd023671723da7fb"),
            (0xa00c, "67be1e4894a2bccffa516af7d387c3442e084d28188b56cb69414ef43dcbc579"),
            (0xa00e, "ec63b356e64d7b88ecca72fcb82414d02e9223990cecbf4e5642efc8b14f61ef"),
            (0xa010, "d974c3a3e8744fe12a74c28d244c426c6da16cb00d6037088f0871febdae8cad")
        }.All(expected => generatedFloorCaches.TryGetValue(expected.Handle, out byte[]? cache) &&
            Convert.ToHexStringLower(SHA256.HashData(cache)) == expected.Hash);
    }

    bool IsCapturedLevelTwelveFirstMoveSource() =>
        Word(world.Player.Data, 0x0096) == 12 &&
        Convert.ToHexStringLower(SHA256.HashData(world.Player.Data.AsSpan(0, 0x6000))) ==
            "d8a44239afee15f5919704a49aa5aed4c4162d33a4ef824588b406334d29165b" &&
        HashWorldHeap(world) == "918095e51587a417e189aa2e9357dd676e828bb637a75101750b10ff0f1d75a2";

    bool IsCapturedLevelTwelveSecondMoveSource() =>
        Word(world.Player.Data, 0x0096) == 12 &&
        Convert.ToHexStringLower(SHA256.HashData(world.Player.Data.AsSpan(0, 0x6000))) ==
            "c87cd26c6e9fabaeed3ee1305a8f10ae0545ba2677eb31a8e12c2435122a1c66" &&
        HashWorldHeap(world) == "742d4087cd78b4fdc1dacc713d37803282cd34192f4c3aeaabdff96347e8e40c";

    bool IsCapturedLevelTwelveThirdMoveSource() =>
        Word(world.Player.Data, 0x0096) == 12 &&
        Convert.ToHexStringLower(SHA256.HashData(world.Player.Data.AsSpan(0, 0x6000))) ==
            "60e977d3f3e3d8c23160c685c61eda88d3fd25cea69eb4301953888f7cc1a662" &&
        HashWorldHeap(world) == "44268e18daf8af04be36b0fdcfede3ffeeeee08ae5fe252b69371bbf5750ecec";

    bool IsCapturedLevelTwelveFourthMoveSource() =>
        Word(world.Player.Data, 0x0096) == 12 &&
        Convert.ToHexStringLower(SHA256.HashData(world.Player.Data.AsSpan(0, 0x6000))) ==
            "8719c56cc66695c966d29405fca7dad40e6cf8cfa8fcde2bd83a12277b2d1904" &&
        HashWorldHeap(world) == "cb8465f3add1f33f8857b3c3de00f0e0b0dc63caad606b8b3aeb2ba8af204daa";

    void CaptureLevelTenMovementSource()
    {
        capturedLevelTenDataSha256 = Convert.ToHexStringLower(
            SHA256.HashData(world.Player.Data.AsSpan(0, 0xD000)));
        capturedLevelTenHeapSha256 = HashWorldHeap(world);
    }

    bool IsCapturedLevelTenMovementSource() =>
        capturedLevelTenDataSha256 == Convert.ToHexStringLower(SHA256.HashData(world.Player.Data.AsSpan(0, 0xD000))) &&
        capturedLevelTenHeapSha256 == HashWorldHeap(world);

    void CaptureLevelNineMovementSource()
    {
        capturedLevelNineDataSha256 = Convert.ToHexStringLower(
            SHA256.HashData(world.Player.Data.AsSpan(0, 0xD000)));
        capturedLevelNineHeapSha256 = HashWorldHeap(world);
    }

    bool IsCapturedLevelNineMovementSource() =>
        capturedLevelNineDataSha256 == Convert.ToHexStringLower(SHA256.HashData(world.Player.Data.AsSpan(0, 0xD000))) &&
        capturedLevelNineHeapSha256 == HashWorldHeap(world);

    void ClearCapturedLevelNineMovement()
    {
        capturedLevelNineFloor = false;
        capturedLevelNineFollowup = false;
        capturedLevelNineDataSha256 = null;
        capturedLevelNineHeapSha256 = null;
    }

    (RecoveredEpisodeTwoStartWorld World, ushort? ActorHandle) RemoveStairAdjacentActor(
        RecoveredEpisodeTwoStartWorld stagedWorld, ItemStore items)
    {
        byte[] data = stagedWorld.Player.Data, creatureCode = image.Data(image.Segments[15]);
        int playerX = data[0x4e23], playerY = data[0x4e22];
        ushort companionHandle = Word(data, 0x425a);
        byte[]? companions = companionHandle == 0 ? null : items.Record(companionHandle);
        for (ushort direction = 1; direction <= 8; direction++)
        {
            MapPosition point = MovementRules.GetDestination(direction, new((short)playerX, (short)playerY))!.Value;
            if (point.X < 0 || point.X >= 64 || point.Y < 0 || point.Y >= 64)
                throw new NotSupportedException("C2 stair approach actor lookup at the map edge is not recovered.");
            int cell = 0x0cf2 + (point.Y * 64 + point.X) * 3;
            byte index = data[cell + 2];
            if (index == 0) continue;
            ushort objectHandle = Word(data, 0x4a66 + index * 2);
            if (objectHandle == 0 || !stagedWorld.MapObjects.TryGetValue(index, out byte[]? mapObject) ||
                !stagedWorld.ObjectHandles.TryGetValue(index, out ushort resolvedHandle) || resolvedHandle != objectHandle)
                throw new NotSupportedException("C2 stair approach actor lookup found an unrecovered map object.");
            byte[] heapObject = items.Record(objectHandle);
            if (!heapObject.AsSpan().SequenceEqual(mapObject))
                throw new InvalidDataException("C2 stair approach map-object copies disagree.");
            ushort actorHandle = Word(mapObject, 0);
            if (actorHandle == 0) continue;
            byte[] actor = items.Record(actorHandle);
            int definition = 0x00c9 + actor[1] * 0x12;
            if (actor.Length < 38 || definition + 2 > creatureCode.Length)
                throw new NotSupportedException("C2 stair approach actor definition is outside the recovered tables.");
            bool activeTarget = data[0x4ee6] != 0 && Word(data, 0x4eea) == actorHandle;
            bool companion = companions is not null && Enumerable.Range(0, Word(companions, 0))
                .Any(slot => Word(companions, 8 + slot * 10) == actorHandle);
            if ((actor[11] & 2) != 0 || activeTarget || companion ||
                (Word(creatureCode, definition) & 0x10) == 0)
                continue;

            ushort contents = Word(mapObject, 2), contentsCount = 0;
            if (contents != 0)
            {
                byte[] list = items.Record(contents);
                if (list.Length < 0x26) throw new InvalidDataException("C2 stair approach map-object contents are truncated.");
                contentsCount = Word(list, 0x24);
                if (contentsCount == 0)
                    throw new NotSupportedException("C2 stair approach cleanup of an empty contents list is not recovered.");
            }
            ItemStore.Put(mapObject, 0, (ushort)0);
            ItemStore.Put(heapObject, 0, (ushort)0);
            if (new MapObjectRecord(0, contents, mapObject[4], mapObject[5], Word(mapObject, 6), contentsCount).IsDiscardable)
            {
                var objects = stagedWorld.MapObjects.ToDictionary();
                var handles = stagedWorld.ObjectHandles.ToDictionary();
                objects.Remove(index); handles.Remove(index);
                ItemStore.Put(data, 0x4a66 + index * 2, (ushort)0);
                data[cell + 2] = 0;
                mapObject.AsSpan().Clear();
                heapObject.AsSpan().Clear();
                if (Word(data, 0x4a66) == 0) ItemStore.Put(data, 0x4a66, objectHandle);
                else items.Free(objectHandle);
                stagedWorld = stagedWorld with { MapObjects = objects, ObjectHandles = handles };
            }
            RemoveScheduledActor(items, data, actorHandle);
            return (stagedWorld, actorHandle);
        }
        return (stagedWorld, null);
    }

    EpisodeTwoMoveResult MoveGeneratedDungeonFloorToLevel(RecoveredEpisodeTwoStartWorld stagedWorld,
        ushort destinationLevel, byte? destinationEntry, uint? generationSeed, string[] messages,
        bool actionAlreadyAdvanced, bool stairTransition = false, bool capturedSouthwestReturn = false)
    {
        byte[] data = stagedWorld.Player.Data;
        bool capturedAlternateSeedStairEntry = stairTransition && Word(data, 0x0096) == 5 &&
            Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0, 0x6000))) == "e6b3deba6c8faa5decb163cdc6c4acf3b9e7771451a751b021ac7017f769834e" &&
            HashWorldHeap(stagedWorld) == "83a59e217db1497d0a55f4655d515f3b5ea94a952942fddd7db098ab0961129c" &&
            generatedFloorNextHandle == 0x6106 && destinationLevel == 6;
        if ((data[0x4fce] != 1 && Word(data, 0x0096) != 2 && !capturedAlternateSeedStairEntry) ||
            Word(data, 0x3d9c + Word(data, 0x0096) * 36) != 0 ||
            Enumerable.Range(0, 12).Any(index => Word(data, 0x42a + index * 14 + 12) != 0))
            throw new NotSupportedException("C2 generated-floor transition requires an uncached active floor and empty companion-transfer slots.");

        if (nextGeneratedCacheHandle is 0 or > 0xfffc)
            throw new NotSupportedException("C2 generated-floor cache handle space is exhausted.");

        var items = new ItemStore(stagedWorld, image);
        if (generatedFloorNextHandle is ushort nextHandle) items.RestoreNextHandle(nextHandle);
        ushort sourceLevel = Word(data, 0x0096), sourceCacheHandle = nextGeneratedCacheHandle;
        ushort? stairActorHandle = null;
        if (stairTransition)
        {
            (stagedWorld, stairActorHandle) = RemoveStairAdjacentActor(stagedWorld, items);
            stagedWorld = stagedWorld with
            {
                Player = stagedWorld.Player with { Items = items.Records.ToDictionary(pair => pair.Key, pair => pair.Value) }
            };
        }
        string sourceDataHash = Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0, 0x6000)));
        Span<byte> sourceSignature = stackalloc byte[0x6000];
        data.AsSpan(0, sourceSignature.Length).CopyTo(sourceSignature);
        sourceSignature.Slice(0x4186, 0x1a).Clear();
        string normalizedSourceHash = Convert.ToHexStringLower(SHA256.HashData(sourceSignature));
        string sourceHeapHash = HashWorldHeap(stagedWorld);
        Span<byte> freshStorySignature = stackalloc byte[0x6000];
        data.AsSpan(0, freshStorySignature.Length).CopyTo(freshStorySignature);
        // The native instruction trace proves these route-specific bytes are untouched through level-three generation.
        freshStorySignature.Slice(0x0980, 0x20).Clear();
        freshStorySignature.Slice(0x0A3A, 2).Clear();
        freshStorySignature.Slice(0x4186, 0x14).Clear();
        freshStorySignature.Slice(0x4EF8, 0x28).Clear();
        string freshStorySourceHash = Convert.ToHexStringLower(SHA256.HashData(freshStorySignature));
        bool directSource = sourceDataHash == "1dd45de35090c5a94cb58181b4184b0d8ad6e942e002ff8c8cc895f95e506fc9" &&
            sourceHeapHash == "8c57648f9f3f2c231b09a24e377948172ead7e9e3b1cf7fd31f9e738e4677b3d";
        bool importedSource = normalizedSourceHash == "1fd83c70dff471663cf938d9cff382aa733495892eb35ed44c06a7ef017b9d4e" &&
            sourceHeapHash == "a234875cb82abc1463e76506a27ba5c5823ffba09dcbb6eb973b6a79c3be9964";
        bool freshStorySource = stairTransition && data[0x4fce] == 0 &&
            freshStorySourceHash == "a746e64db7772511c908ad74c63c5ed5697d5ce3cf3d0b5860c211af207beb1a" &&
            sourceHeapHash == "9cd85bc9f5e8834f3f3a1ce568f7470d761356a69c2307be91fa6b2c2736cacc";
        if (sourceLevel == 2 && !directSource && !importedSource && !freshStorySource)
            throw new NotSupportedException("C2 level-two generated descent is connected only for captured states with an exact native replay.");
        int destinationDescriptor = 0x3d9c + destinationLevel * 36;
        ushort destinationCacheHandle = Word(data, destinationDescriptor);
        Dictionary<ushort, byte[]> stagedCaches = generatedFloorCaches.ToDictionary(pair => pair.Key, pair => pair.Value);
        if (sourceLevel == 2 && data[0x4fce] == 1)
        {
            stagedCaches.Add(sourceCacheHandle,
                EpisodeTwoLevelCacheRecovery.Save(stagedWorld, sourceCacheHandle));
            stagedWorld = EpisodeTwoLevelCacheRecovery.ClearActiveFloor(stagedWorld, items);
        }
        else if (capturedAlternateSeedStairEntry)
        {
            // Native 1038:0c6c receives this exact source map and transforms it in place.
        }
        else if (sourceLevel != 2 && data[0x4fce] == 1)
        {
            stagedCaches.Add(sourceCacheHandle, EpisodeTwoLevelCacheRecovery.Save(stagedWorld, sourceCacheHandle));
            stagedWorld = EpisodeTwoLevelCacheRecovery.ClearActiveFloor(stagedWorld, items);
        }
        ItemStore.Put(data, 0x0096, destinationLevel);
        int levelDescriptor = 0x3da0 + destinationLevel * 36;
        ItemStore.Put(data, 0x0388, data[levelDescriptor]);
        ItemStore.Put(data, 0x038a, data[levelDescriptor + 1]);
        if (destinationCacheHandle != 0)
        {
            if (!stagedCaches.Remove(destinationCacheHandle, out byte[]? cache))
                throw new NotSupportedException("C2 generated-level cache handle has no session-owned floor payload.");
            uint worldClock = ItemStore.Read32(data, 0x3d0a);
            uint savedClock = BinaryPrimitives.ReadUInt32LittleEndian(cache);
            stagedWorld = EpisodeTwoLevelCacheRecovery.Decode(cache, stagedWorld, items, out int consumed);
            if (consumed != cache.Length) throw new InvalidDataException("C2 generated-level cache restore left unread bytes.");
            ItemStore.Put32(data, 0x3d0a, worldClock);
            if (capturedSouthwestReturn)
                AdvanceSouthwestCachedDayEvent(data, items, savedClock, worldClock);
            ItemStore.Put(data, destinationDescriptor, (ushort)0);
        }
        else
        {
            uint seed = generationSeed ?? StartupClockRules.Sample(readLocalClock, startupTimeZone);
            stagedWorld = EpisodeTwoGeneratedLevelBuilder.Create(image, stagedWorld, items, seed);
        }

        byte x, y;
        if (destinationEntry is byte entryIndex)
        {
            int entry = 0x3da2 + destinationLevel * 36 + entryIndex * 4;
            x = data[entry + 1];
            y = data[entry];
        }
        else
        {
            uint random = ItemStore.Read32(data, 0x4fca);
            MapPosition? landing = EpisodeTwoDungeonFloorPlacementRules.Find(data, 1, index =>
            {
                if (!stagedWorld.MapObjects.TryGetValue(index, out byte[]? record) || record.Length < 8)
                    throw new InvalidDataException("C2 random floor arrival references an unresolved map object.");
                return new(ItemStore.Word(record, 0), ItemStore.Word(record, 2), record[4], record[5],
                    ItemStore.Word(record, 6));
            }, ref random);
            if (landing is not MapPosition point)
                throw new NotSupportedException("C2 random floor arrival has no available native landing cell.");
            ItemStore.Put32(data, 0x4fca, random);
            x = checked((byte)point.Y);
            y = checked((byte)point.X);
        }
        if (x >= stagedWorld.Width || y >= stagedWorld.Height)
            throw new InvalidDataException("C2 generated-floor stair entry lies outside the loaded map.");
        data[0x4e24] = data[0x4e22]; data[0x4e25] = data[0x4e23];
        data[0x4e23] = x; data[0x4e22] = y;
        VisibilityRules.MarkNearby(data.AsSpan(0x0cf2, stagedWorld.Height * 64 * 3), stagedWorld.Width,
            stagedWorld.Height, new(x, y), Word(data, 0x4e26));
        int cell = 0x0cf2 + (y * 64 + x) * 3;
        if ((data[cell + 1] & 8) != 0)
            RoomRevealRules.Reveal(data.AsSpan(0x0cf2, stagedWorld.Height * 64 * 3), stagedWorld.Width,
                stagedWorld.Height, new(x, y), tileRevealMarkers, tileDefinitions);

        if (stairActorHandle is ushort carriedActor)
            stagedWorld = PlaceStairActor(data, stagedWorld, items, carriedActor, new(x, y));

        if (destinationCacheHandle != 0) SynchronizeGeneratedFloorActorClocks(data, items);
        var expiryMessages = new List<string>();
        if (!actionAlreadyAdvanced)
        {
            ushort elapsed = ActionCostRules.ScaleRatio(
                ActionCostRules.ScalePercent(50, Word(data, 0x4e1e)), Word(data, 0x4e1c), Word(data, 0x4e1a));
            AdvanceCalendar(data, elapsed, expiryMessages.Add);
            if (elapsed != 0) data[0x4e2e] = 0;
        }
        byte[][] actors = ReadScheduledActors(data, items);
        var actorMessages = new List<string>();
        if (!RunGeneratedFloorActors(data, stagedWorld, items, actors, new(x, y), actorMessages,
                out _,
                allowCapturedRandomMoves: destinationCacheHandle != 0))
            throw new NotSupportedException("C2 generated-floor transition reached an unrecovered actor turn.");

        stagedWorld = stagedWorld with
        {
            Player = stagedWorld.Player with { Items = items.Records.ToDictionary(pair => pair.Key, pair => pair.Value) }
        };
        world = stagedWorld;
        generatedFloorNextHandle = items.NextHandle;
        generatedFloorCaches.Clear();
        foreach (var pair in stagedCaches) generatedFloorCaches.Add(pair.Key, pair.Value);
        nextGeneratedCacheHandle = checked((ushort)(sourceCacheHandle + 2));
        messages = [.. messages, .. expiryMessages, .. actorMessages];
        return new(true, ReadState(), messages.Length == 0 ? null : string.Join("\n", messages));
    }

    static void AdvanceSouthwestCachedDayEvent(byte[] data, ItemStore items, uint savedClock, uint worldClock)
    {
        uint elapsed = unchecked(worldClock - savedClock) / 600;
        byte[][] actors = ReadScheduledActors(data, items);
        if (elapsed != 5 || Word(data, 0x425a) != 0 || Word(data, 0x4ee6) != 1 ||
            Word(data, 0x4ee8) != 0x90 || Word(data, 0x4eea) != 0 || Word(data, 0x4eec) != 0 ||
            Word(data, 0x4eee) != 0 || !actors.Any(actor => actor[1] == 0x13) ||
            !actors.Any(actor => actor[1] == 0x88))
            throw new NotSupportedException("C2 southwest cached return reached an unrecovered native day-list state.");

        // Native 1068:0332 advances the stage-zero 0x90 callback and leaves six days on stage one.
        ItemStore.Put(data, 0x4ee6, 6);
        ItemStore.Put(data, 0x4eea, 1);
    }

    internal bool RunGeneratedFloorActors(byte[] data, RecoveredEpisodeTwoStartWorld stagedWorld, ItemStore items,
        byte[][] actors, MapPosition actorTarget, List<string> messages, out bool actorActive,
        bool allowCapturedRandomMoves = false, bool allowCapturedSpecies77 = false,
        bool allowCapturedLevelNineteenDownStairRoute = false, bool allowCapturedLevelTwentyFirstMove = false,
        bool allowCapturedLevelTwentySecondFrontier = false, bool allowCapturedLevelTwentyThirdFrontier = false,
        bool allowCapturedLevelTwentyFourthFrontier = false, bool allowCapturedLevelTwentyFifthFrontier = false,
        bool allowCapturedLevelTwentySixthFrontier = false, bool allowCapturedLevelTwentySeventhFrontier = false,
        bool allowCapturedLevelTwentyTenthFrontier = false, bool allowCapturedLevelTwentyEleventhFrontier = false,
        bool allowCapturedLevelTwentyArrivalAction9 = false, bool preserveLevelTwentyArrivalSpecies24Target = false)
    {
        actorActive = false;
        for (int actorIndex = 0; actorIndex < actors.Length; actorIndex++)
        {
            byte[] actor = actors[actorIndex];
            uint now = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x3d0a));
            if (actor[1] == 20 && actor[2] < actor[4])
            {
                ushort growthClock = Word(actor, 30);
                ushort currentClock = unchecked((ushort)now);
                if (growthClock == 0) ItemStore.Put(actor, 30, unchecked((ushort)(currentClock + 20)));
                else if (growthClock < currentClock)
                {
                    actor[2]++;
                    ItemStore.Put(actor, 30, unchecked((ushort)(growthClock + 20)));
                }
            }
            uint due = BinaryPrimitives.ReadUInt32LittleEndian(actor.AsSpan(14));
            if (actor[1] == 97)
            {
                if (!RunGeneratedManticoreHandler(data, stagedWorld, items, actor, actorTarget, now, messages,
                        out bool manticoreActive))
                    throw new NotSupportedException($"C2 species97 turn is unrecovered at ({actor[23]},{actor[22]}), flags 0x{ItemStore.Word(actor, 10):x4}, due 0x{due:x8}, world 0x{now:x8}, RNG 0x{ItemStore.Read32(data, 0x4fca):x8}.");
                actorActive |= manticoreActive;
            }
            else if (allowCapturedLevelNineteenDownStairRoute && actor[1] == 119 && due >= now)
                continue;
            else if (actor[1] == 119 && !allowCapturedLevelNineteenDownStairRoute)
            {
                if ((actor[10] & 1) == 0 || due >= now)
                {
                    if (!EpisodeTwoCreatureMovementRules.TryRunSpecies119NoDueTurn(data, actor,
                            image.Data(image.Segments[15]), terrainDefinitions, out _))
                        throw new NotSupportedException($"C2 species119 turn is unrecovered at ({actor[23]},{actor[22]}), flags 0x{ItemStore.Word(actor, 10):x4}, due 0x{due:x8}, world 0x{now:x8}, RNG 0x{ItemStore.Read32(data, 0x4fca):x8}.");
                }
                else
                {
                    uint randomBefore = ItemStore.Read32(data, 0x4fca);
                    if (!(allowCapturedLevelTwentyFirstMove || allowCapturedLevelTwentyArrivalAction9 ||
                          allowCapturedLevelTwentySecondFrontier ||
                          allowCapturedLevelTwentyThirdFrontier || allowCapturedLevelTwentyFourthFrontier ||
                          allowCapturedLevelTwentyFifthFrontier || allowCapturedLevelTwentySixthFrontier ||
                          allowCapturedLevelTwentySeventhFrontier || allowCapturedLevelTwentyEleventhFrontier) ||
                        !RunGeneratedSpecies119DueTurn(data, stagedWorld, items, actor, now, messages))
                        throw new NotSupportedException($"C2 species119 due turn is unrecovered at ({actor[23]},{actor[22]}), flags 0x{ItemStore.Word(actor, 10):x4}, due 0x{due:x8}, world 0x{now:x8}, RNG entry 0x{randomBefore:x8}, exit 0x{ItemStore.Read32(data, 0x4fca):x8}.");
                }
            }
            else if (actor[1] == 120)
            {
                if (!EpisodeTwoCreatureMovementRules.TryRunSpecies120NoDueTurn(data, actor,
                        image.Data(image.Segments[15]), terrainDefinitions, out _))
                    throw new NotSupportedException($"C2 species120 due turn is unrecovered at ({actor[23]},{actor[22]}), flags 0x{ItemStore.Word(actor, 10):x4}, due 0x{due:x8}, world 0x{now:x8}, RNG 0x{ItemStore.Read32(data, 0x4fca):x8}.");
            }
            else if (actor[1] == 24)
            {
                if (EpisodeTwoCreatureMovementRules.TryRunSpecies24NoDueTurn(data, actor,
                        image.Data(image.Segments[15]), terrainDefinitions, out _))
                    continue;
                if (!RunGeneratedDefaultActor(data, stagedWorld, items, actor, actorTarget, now, messages,
                        preserveTargetOnNoStep: preserveLevelTwentyArrivalSpecies24Target))
                    throw new NotSupportedException($"C2 species24 due turn is unrecovered at ({actor[23]},{actor[22]}), flags 0x{ItemStore.Word(actor, 10):x4}, due 0x{due:x8}, world 0x{now:x8}, RNG 0x{ItemStore.Read32(data, 0x4fca):x8}.");
                actorActive = true;
            }
            else if (TryWakeGeneratedDefaultActor(data, actor, now, allowCapturedLevelNineteenDownStairRoute))
                continue;
            else if (IsCapturedEvilWarriorAdjacentShadow(data, actor, due, now))
            {
                actor[24] = data[0x4e22];
                actor[25] = data[0x4e23];
            }
            else if (IsCapturedSpecies65ClockOnlyTurn(data, actor, due, now))
                BinaryPrimitives.WriteUInt32LittleEndian(actor.AsSpan(14), now);
            else if ((IsRecoveredC2ThiefCommonTurn(actor) || IsRecoveredC2ThiefSummonClockOnlyTurn(actor)) && due >= now)
                BinaryPrimitives.WriteUInt32LittleEndian(actor.AsSpan(14), now);
            else if (actor[1] == 0 && (actor[10] & 1) != 0 && due < now)
            {
                bool teleportFallback = false, phaseDoorFallback = false, slowFallback = false, healFallback = false, boltFallback = false;
                bool thiefAction = RunRecoveredC2ThiefTeleportAction(data, stagedWorld, items, actor, now, messages, ref teleportFallback) ||
                    RunRecoveredC2ThiefPhaseDoorAction(data, stagedWorld, items, actor, now, messages, ref phaseDoorFallback) ||
                    RunRecoveredC2ThiefSlowAction(data, items, actor, now, messages, ref slowFallback) ||
                    RunRecoveredC2ThiefHealAction(data, actor, now, messages, ref healFallback) ||
                    RunRecoveredC2ThiefSummonAction(data, stagedWorld, items, actor, now, messages) ||
                    RunRecoveredC2ThiefBoltAction(data, actor, now, messages, out boltFallback);
                bool thiefDefaultFallback = teleportFallback || phaseDoorFallback || slowFallback || healFallback || boltFallback;
                if (!thiefAction && IsC2ThiefEmptySelectorCandidate(data, actor, due, now))
                {
                    RandomStep selectorRoll = EpisodeTwoRandomRules.Next(ItemStore.Read32(data, 0x4fca), 4);
                    ItemStore.Put32(data, 0x4fca, selectorRoll.State);
                    if (selectorRoll.Value != 0)
                    {
                        RandomStep emptyMaskRoll = EpisodeTwoRandomRules.Next(selectorRoll.State, 0);
                        ItemStore.Put32(data, 0x4fca, emptyMaskRoll.State);
                        throw new NotSupportedException($"C2 species-zero selector reaches the native zero-mask loop at 1078:1d60 / 1040:1c94; state 0x0000, RNG 0x{emptyMaskRoll.State:x8}.");
                    }
                    thiefDefaultFallback = true;
                }
                actorActive |= thiefAction;
                if (thiefAction)
                {
                    byte[][] scheduled = ReadScheduledActors(data, items);
                    if (scheduled.Length > actors.Length)
                    {
                        actors = scheduled;
                        actorIndex = -1;
                    }
                }
                bool commonThiefTurn = IsRecoveredC2ThiefCommonTurn(actor);
                if (!thiefAction && (thiefDefaultFallback || commonThiefTurn))
                {
                    if (commonThiefTurn && ItemStore.Word(actor, 32) >= 10 && IsC2ThiefCounterAction(data, actor))
                        ItemStore.Put(actor, 32, unchecked((ushort)(ItemStore.Word(actor, 32) - 1)));
                    if (!RunGeneratedDefaultActor(data, stagedWorld, items, actor, actorTarget, now, messages))
                        throw new NotSupportedException($"C2 generated-floor species-0 turn is unrecovered at ({actor[23]},{actor[22]}), flags 0x{ItemStore.Word(actor, 10):x4}, state 0x{ItemStore.Word(actor, 30):x4}, action counter 0x{ItemStore.Word(actor, 32):x4}, due 0x{due:x8}, world 0x{now:x8}, RNG 0x{ItemStore.Read32(data, 0x4fca):x8}.");
                }
                else if (!thiefAction)
                    throw new NotSupportedException($"C2 generated-floor species-0 turn is unrecovered at ({actor[23]},{actor[22]}), flags 0x{ItemStore.Word(actor, 10):x4}, state 0x{ItemStore.Word(actor, 30):x4}, action counter 0x{ItemStore.Word(actor, 32):x4}, due 0x{due:x8}, world 0x{now:x8}, RNG 0x{ItemStore.Read32(data, 0x4fca):x8}.");
            }
            else if (actor[1] == 66)
            {
                if (!RunGeneratedGlobTurn(data, stagedWorld, actor, messages, out bool globActive))
                    throw new NotSupportedException($"C2 generated-floor Glob turn is unrecovered at ({actor[23]},{actor[22]}), flags 0x{ItemStore.Word(actor, 10):x4}, due 0x{due:x8}, world 0x{now:x8}, RNG 0x{ItemStore.Read32(data, 0x4fca):x8}.");
                actorActive |= globActive;
            }
            else if (actor[1] == 23 && due >= now) continue;
            else if ((allowCapturedLevelTwentyTenthFrontier || allowCapturedLevelTwentyEleventhFrontier) &&
                     actor[1] == 79 && (actor[10] & 1) != 0 && due < now)
            {
                if (!RunGeneratedDefaultActor(data, stagedWorld, items, actor, actorTarget, now, messages,
                        allowCapturedSpecialDescriptor: true, allowCapturedSpecies79MixedSentinel: true))
                    throw new NotSupportedException("C2 level-twenty captured species79 turn is not recovered.");
                actorActive = true;
            }
            else if ((actor[10] & 1) != 0 && due < now &&
                (UsesRecoveredGeneratedActorHandler(actor) ||
                 capturedLevelNineMovementInProgress && Word(data, 0x0096) == 9 && actor[1] == 23 ||
                 allowCapturedLevelNineteenDownStairRoute && actor[1] == 119 ||
                 (capturedLevelElevenSecondMove || capturedLevelElevenThirdMove || capturedLevelElevenThirdMoveBranch ||
                  capturedLevelElevenFourthMove || capturedLevelElevenFourthMoveBranch || capturedLevelTenReturnDown ||
                  capturedLevelElevenSecretRouteTurn) &&
                 actor[1] == 21 || allowCapturedRandomMoves &&
                    (IsCapturedGeneratedRandomMove(data, actor) || IsCapturedGeneratedWanderMove(actor)) ||
                    allowCapturedSpecies77 && IsCapturedLevelTenSpecies77(data, actor)))
            {
                bool handled = RunGeneratedDefaultActor(data, stagedWorld, items, actor, actorTarget, now, messages,
                    allowCapturedSpecialDescriptor: capturedLevelTwelveRouteTurn || capturedLevelTwelveFirstMoveTurn || capturedLevelTwelveSecondMoveTurn ||
                        capturedLevelTwelveThirdMoveTurn ||
                        capturedLevelTwelveFourthMoveTurn ||
                        allowCapturedLevelNineteenDownStairRoute && actor[1] == 119 ||
                        allowCapturedSpecies77 && IsCapturedLevelTenSpecies77(data, actor));
                if (handled && allowCapturedLevelNineteenDownStairRoute && actor[1] == 119)
                {
                    RandomStep step = EpisodeTwoRandomRules.Next(ItemStore.Read32(data, 0x4fca), 100);
                    ItemStore.Put32(data, 0x4fca, step.State);
                }
                if (!handled)
                    throw new NotSupportedException($"C2 generated-floor turn is unrecovered for species {actor[1]} at ({actor[23]},{actor[22]}), flags 0x{ItemStore.Word(actor, 10):x4}, deadline 0x{ItemStore.Read32(actor, 14):x8}, counter 0x{ItemStore.Word(actor, 32):x4}, due 0x{due:x8}, world 0x{now:x8}, RNG 0x{ItemStore.Read32(data, 0x4fca):x8}, messages [{string.Join(" | ", messages)}].");
            }
            else if (EpisodeTwoCreatureMovementRules.IsSpecies136VisibleMessageTurn(data, actor, terrainDefinitions))
            {
                if (pendingSpecies136MessageData is not null && ReferenceEquals(pendingSpecies136MessageData, data))
                    throw new NotSupportedException("Multiple C2 species136 message boxes in one actor pass are not recovered.");
                ItemStore.Put(actor, 30, 1);
                BinaryPrimitives.WriteUInt32LittleEndian(actor.AsSpan(14), now);
                pendingSpecies136MessageData = data;
            }
            else if (EpisodeTwoCreatureMovementRules.IsSpecies136ClockOnlyTurn(data, actor, terrainDefinitions))
                BinaryPrimitives.WriteUInt32LittleEndian(actor.AsSpan(14), now);
            else if (IsCapturedLevelNineteenDormantClock(data, actor, now,
                         allowCapturedLevelNineteenDownStairRoute))
                BinaryPrimitives.WriteUInt32LittleEndian(actor.AsSpan(14), now);
            else if (actor[1] is >= 35 and <= 58)
            {
                uint random = ItemStore.Read32(data, 0x4fca);
                bool clockOnly = EpisodeTwoCreatureMovementRules.TryRunCommonClockOnlyTurn(data, actor,
                    image.Data(image.Segments[15]), terrainDefinitions, ref random);
                ItemStore.Put32(data, 0x4fca, random);
                if (!clockOnly)
                {
                    if ((actor[10] & 1) == 0 || ItemStore.Read32(actor, 14) >= now ||
                        !RunGeneratedDefaultActor(data, stagedWorld, items, actor, actorTarget, now, messages))
                        throw new NotSupportedException($"C2 generated-floor turn is unrecovered for species {actor[1]} at ({actor[23]},{actor[22]}), flags 0x{ItemStore.Word(actor, 10):x4}, due 0x{due:x8}, world 0x{now:x8}, RNG 0x{ItemStore.Read32(data, 0x4fca):x8}.");
                    actorActive = true;
                }
            }
            else if (!EpisodeTwoLevelTwoRecovery.TryRunClockOnlyDefaultActors(image, data, [actor], allowActiveDefault: true))
                throw new NotSupportedException($"C2 generated-floor turn is unrecovered for species {actor[1]} at ({actor[23]},{actor[22]}), flags 0x{ItemStore.Word(actor, 10):x4}, due 0x{due:x8}, world 0x{now:x8}, RNG 0x{ItemStore.Read32(data, 0x4fca):x8}.");
            if (data[0x4fce] == 4) break;
        }
        return true;
    }

    internal bool RunGeneratedGlobParalysis(byte[] data, RecoveredEpisodeTwoStartWorld stagedWorld,
        byte[] actor, List<string> messages)
    {
        if (actor.Length != 38 || actor[6] == 0 || actor[21] is > 7 and not 0xff ||
            actor[24] == 0xff != (actor[25] == 0xff)) return false;
        var origin = new MapPosition(actor[23], actor[22]);
        var player = new MapPosition(data[0x4e23], data[0x4e22]);
        bool adjacent = MovementRules.GetDistance(origin, player) == 1;

        int cell = 0x0cf2 + (origin.Y * 64 + origin.X) * 3;
        byte objectIndex = data[cell + 2];
        if (objectIndex == 0 || !stagedWorld.MapObjects.TryGetValue(objectIndex, out byte[]? mapObject) ||
            !stagedWorld.ObjectHandles.TryGetValue(objectIndex, out ushort objectHandle) ||
            objectHandle != ItemStore.Word(data, 0x4a66 + objectIndex * 2) ||
            ItemStore.Word(mapObject, 0) != ItemStore.Word(actor, 28))
            return false;

        ItemStore? items = null;
        ushort floorList = ItemStore.Word(mapObject, 2);
        if (floorList != 0)
        {
            ushort loot = ItemStore.Word(actor, 8);
            if (loot == floorList) return false;
            items = new ItemStore(stagedWorld, image);
            byte[] contents = items.Record(floorList);
            ushort floorCount = ItemStore.Word(contents, 36), floorCapacity = ItemStore.Word(contents, 38);
            if (floorCount == 0 || floorCapacity != floorCount ||
                contents.Length != 40 + floorCapacity * 5 || ItemStore.Word(contents, 6) != 0) return false;
            foreach (ushort child in items.Contents(floorList))
            {
                if (child == 0) return false;
                _ = items.Record(child);
            }
            if (loot == 0) ItemStore.Put(actor, 8, floorList);
            else
            {
                byte[] destination = items.Record(loot);
                if (destination.Length != 45 || ItemStore.Word(destination, 36) != 1 ||
                    ItemStore.Word(destination, 38) != 1 || ItemStore.Word(destination, 43) == 0) return false;
                _ = items.Record(ItemStore.Word(destination, 43));
                if (stagedWorld.Player.Items is not IDictionary<ushort, byte[]> liveItems ||
                    !liveItems.ContainsKey(loot) || !liveItems.ContainsKey(floorList)) return false;
                // Native append can partially succeed; test the full merge before touching the live floor list.
                var probe = CloneWorld(stagedWorld);
                var probeItems = new ItemStore(probe, image);
                probeItems.RequireOrdinaryMerge(loot, floorList);
                if (!probeItems.MergeOrdinaryInventories(loot, floorList)) return false;
                if (!items.MergeOrdinaryInventories(loot, floorList)) return false;
                liveItems[loot] = items.Record(loot);
                liveItems.Remove(floorList);
            }
            ItemStore.Put(mapObject, 2, 0);
        }

        if (adjacent && EpisodeTwoCreatureAttackActions.RunGlobParalysis(data, actor, image, messages)) return true;
        items ??= new ItemStore(stagedWorld, image);
        uint now = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x3d0a));
        if (Word(data, 0x4a4a) != 0)
        {
            for (int turn = 0; turn < 16 && BinaryPrimitives.ReadUInt32LittleEndian(actor.AsSpan(14)) < now; turn++)
                if (!RunGeneratedDefaultActor(data, stagedWorld, items, actor, player, now, messages)) return false;
            return BinaryPrimitives.ReadUInt32LittleEndian(actor.AsSpan(14)) >= now;
        }
        return RunGeneratedDefaultActor(data, stagedWorld, items, actor, player, now, messages);
    }

    internal bool RunGeneratedGlobTurn(byte[] data, RecoveredEpisodeTwoStartWorld stagedWorld,
        byte[] actor, List<string> messages, out bool active)
    {
        active = false;
        uint random = ItemStore.Read32(data, 0x4fca);
        bool clockOnly = EpisodeTwoCreatureMovementRules.TryRunCustomClockOnlyTurn(data, actor,
            image.Data(image.Segments[15]), image.Data(image.Segments[17]), ref random);
        ItemStore.Put32(data, 0x4fca, random);
        if (clockOnly) return true;
        if ((actor[10] & 1) == 0 || BinaryPrimitives.ReadUInt32LittleEndian(actor.AsSpan(14)) >=
            BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x3d0a))) return false;
        active = RunGeneratedGlobParalysis(data, stagedWorld, actor, messages);
        return active;
    }

    bool RunGeneratedSpecies119DueTurn(byte[] data, RecoveredEpisodeTwoStartWorld stagedWorld,
        ItemStore items, byte[] actor, uint now, List<string> messages)
    {
        // The caller admits this path only from native-fingerprinted level-twenty movement frontiers.
        bool captured = actor.Length == 46 && actor[1] == 119;
        if (!captured) return false;

        var origin = new MapPosition(actor[23], actor[22]);
        var player = new MapPosition(data[0x4e23], data[0x4e22]);
        bool visible = VisibilityRules.HasLineOfSight(origin, player, point =>
            (terrainDefinitions[0xf6 + data[0x0cf2 + (point.Y * 64 + point.X) * 3] * 4] & 0x40) == 0);
        if (MovementRules.GetDistance(origin, player) == 1)
        {
            RandomStep roll = EpisodeTwoRandomRules.Next(ItemStore.Read32(data, 0x4fca), 100);
            ItemStore.Put32(data, 0x4fca, roll.State);
            if (roll.Value < 20)
            {
                actor[26] = 0;
                EpisodeTwoCreatureAttackActions.RunDescriptor(data, actor, image, messages,
                    [0x04, 0x02, 0x00, 0x61]);
                return true;
            }
        }
        if (ItemStore.Word(actor, 32) == 0 && visible)
        {
            RandomStep roll = EpisodeTwoRandomRules.Next(ItemStore.Read32(data, 0x4fca), 100);
            ItemStore.Put32(data, 0x4fca, roll.State);
            if (roll.Value < 20)
            {
                actor[26] = 0;
                EpisodeTwoCreatureAttackActions.RunDescriptor(data, actor, image, messages,
                    [0x06, 0x02, 0x00, 0x81]);
                ItemStore.Put(actor, 32, (ushort)1);
                return true;
            }
        }
        if ((ItemStore.Word(actor, 10) & 0x80) != 0 && ItemStore.Word(actor, 30) == 0 && visible)
        {
            RandomStep gate = EpisodeTwoRandomRules.Next(ItemStore.Read32(data, 0x4fca), 100);
            ItemStore.Put32(data, 0x4fca, gate.State);
            if (gate.Value < 10)
            {
                ItemStore.Put(actor, 30, (ushort)1);
                RandomStep summon = EpisodeTwoRandomRules.Next(ItemStore.Read32(data, 0x4fca), 100);
                ItemStore.Put32(data, 0x4fca, summon.State);
                if (summon.Value < 50)
                {
                    byte[] templates = image.Data(image.Segments[16]);
                    int templateOffset = Word(templates, 0x11b8 + actor[1] * 2);
                    if (templateOffset == 0 || templateOffset + 34 > templates.Length)
                        throw new NotSupportedException("C2 species119 gate summon has no recovered creature template.");
                    int templateLength = 34 + templates[templateOffset + 18] * 4;
                    if (templateOffset + templateLength > templates.Length)
                        throw new InvalidDataException("C2 species119 gate-summon template is truncated.");

                    MapObjectRecord Resolve(byte index)
                    {
                        if (!stagedWorld.MapObjects.TryGetValue(index, out byte[]? record) ||
                            !stagedWorld.ObjectHandles.TryGetValue(index, out ushort handle) ||
                            Word(data, 0x4a66 + index * 2) != handle)
                            throw new NotSupportedException("C2 species119 gate-summon cell references an unresolved map object.");
                        return new(Word(record, 0), Word(record, 2), record[4], record[5], Word(record, 6));
                    }

                    MapPosition? point = EpisodeTwoRoomSpawnRules.FindAdjacent(data, terrainDefinitions, 5, origin, Resolve);
                    uint random = ItemStore.Read32(data, 0x4fca);
                    point ??= EpisodeTwoRoomSpawnRules.FindRandom(data, terrainDefinitions, 5, Resolve, ref random);
                    ItemStore.Put32(data, 0x4fca, random);
                    if (point is not MapPosition destination)
                        throw new NotSupportedException("C2 species119 gate summon has no recovered free map cell.");

                    ushort depth = Word(data, 0x3d98 + Word(data, 0x0096) * 0x24);
                    byte[] itemDefinitions = image.Data(image.Segments[11]);
                    ushort summoned = EntityCreationRules.Create(templates.AsSpan(templateOffset, templateLength), 14,
                        depth, Word(data, 0x4c60), Word(data, 0x00a8), now, itemDefinitions, ref random,
                        items.Allocate, items.CreateContainer, (container, child) => items.Append(container, child, false),
                        items.Free, randomStep: EpisodeTwoRandomRules.Next);
                    if (summoned == 0)
                        throw new NotSupportedException("C2 species119 gate summon allocation failed.");

                    byte[] entity = items.Record(summoned);
                    entity[10] = (byte)((entity[10] | 1) & 0xf7);
                    entity[21] = 0xff;
                    entity[22] = checked((byte)destination.Y);
                    entity[23] = checked((byte)destination.X);
                    entity[24] = data[0x4e22];
                    entity[25] = data[0x4e23];
                    ItemStore.Put(entity, 30, (ushort)1);
                    ItemStore.Put32(entity, 14, now);
                    int cell = 0x0cf2 + (destination.Y * 64 + destination.X) * 3;
                    byte objectIndex = data[cell + 2];
                    if (objectIndex == 0)
                    {
                        var occupied = new bool[256];
                        foreach (byte index in stagedWorld.MapObjects.Keys) occupied[index] = true;
                        objectIndex = MapObjectAllocation.FindFreeSlot(occupied);
                        if (objectIndex == 0) throw new NotSupportedException("C2 species119 gate-summon map-object slots are exhausted.");
                        byte[] mapObject = new byte[8];
                        ushort objectHandle = items.Allocate(mapObject);
                        ((Dictionary<byte, byte[]>)stagedWorld.MapObjects).Add(objectIndex, mapObject);
                        ((Dictionary<byte, ushort>)stagedWorld.ObjectHandles).Add(objectIndex, objectHandle);
                        ItemStore.Put(data, 0x4a66 + objectIndex * 2, objectHandle);
                        data[cell + 2] = objectIndex;
                    }
                    if (!stagedWorld.MapObjects.TryGetValue(objectIndex, out byte[]? destinationObject) ||
                        !stagedWorld.ObjectHandles.TryGetValue(objectIndex, out ushort destinationHandle))
                        throw new InvalidDataException("C2 species119 gate-summon map object is unresolved.");
                    ItemStore.Put(destinationObject, 0, summoned);
                    destinationObject.CopyTo(items.Record(destinationHandle), 0);
                    items.RegisterEntity(summoned);
                    messages.Add($"The {OriginalTextRecovery.Read(image,
                        (ushort)(Word(image.Data(image.Segments[15]), 0x0c32 + actor[1] * 2) & 0x3fff))} opens a gate!");
                    actor[26] = 0;
                    actor[10] &= 0xf7;
                    actor[24] = data[0x4e22];
                    actor[25] = data[0x4e23];
                    ItemStore.Put32(actor, 14, unchecked(ItemStore.Read32(actor, 14) + 50));
                    ItemStore.Put32(data, 0x4fca, random);
                    return true;
                }
                ItemStore.Put32(actor, 14, unchecked(ItemStore.Read32(actor, 14) + 50));
            }
        }
        actor[26] = 0;
        return RunGeneratedDefaultActor(data, stagedWorld, items, actor, player, now, messages,
            allowCapturedSpecialDescriptor: true);
    }

    static bool UsesRecoveredGeneratedActorHandler(byte[] actor) =>
        actor[1] is not (0 or 5 or >= 21 and <= 24 or 66 or >= 118 and <= 121 or 131 or >= 132 and <= 136);

    internal bool TryWakeGeneratedDefaultActor(byte[] data, byte[] actor, uint now,
        bool allowCapturedLevelNineteenDownStairRoute = false)
    {
        if ((!UsesRecoveredGeneratedActorHandler(actor) && actor[1] != 21 &&
             !(allowCapturedLevelNineteenDownStairRoute && actor[1] == 119)) ||
            actor[1] == 97 || actor[1] is >= 35 and <= 58) return false;
        int x = actor[23], y = actor[22], playerX = data[0x4e23], playerY = data[0x4e22];
        var origin = new MapPosition((short)x, (short)y);
        var player = new MapPosition((short)playerX, (short)playerY);
        int distance = MovementRules.GetDistance(origin, player);
        byte range = image.Data(image.Segments[15])[0x00bd + actor[1] * 0x12 + 4];
        bool visible = VisibilityRules.HasLineOfSight(origin, player, point =>
            (terrainDefinitions[0xf6 + data[0x0cf2 + (point.Y * 64 + point.X) * 3] * 4] & 0x40) == 0);
        int playerCell = 0x0cf2 + (playerY * 64 + playerX) * 3;
        bool seesPlayer = visible && (distance < range || (data[playerCell + 1] & 4) != 0);
        ushort flags = ItemStore.Word(actor, 10);
        if ((flags & 0x201) == 0 && distance < range && seesPlayer)
        {
            if ((flags & 0x80) != 0) actor[10] |= 1;
            else
            {
                RandomStep wake = EpisodeTwoRandomRules.Next(ItemStore.Read32(data, 0x4FCA), 2);
                ItemStore.Put32(data, 0x4FCA, wake.State);
                if (wake.Value != 0) actor[10] |= 1;
            }
        }
        if ((actor[10] & 1) == 0)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(actor.AsSpan(14), now);
            return true;
        }
        bool species96AdjacentTurn = actor[1] == 96 && BinaryPrimitives.ReadUInt32LittleEndian(actor.AsSpan(14)) < now &&
            distance == 1;
        if (seesPlayer && !species96AdjacentTurn)
        {
            actor[24] = data[0x4e22];
            actor[25] = data[0x4e23];
        }
        return false;
    }

    static readonly byte[] GeneratedManticoreSpike = [0x02, 0x3f, 0x00, 0x66];

    bool RunGeneratedManticoreHandler(byte[] data, RecoveredEpisodeTwoStartWorld stagedWorld, ItemStore items,
        byte[] actor, MapPosition actorTarget, uint now, List<string> messages, out bool active)
    {
        active = false;
        if (actor.Length != 42 || actor[1] != 97 || actor[6] == 0 || actor[21] is > 7 and not 0xff ||
            actor[24] != 0xff && actor[25] == 0xff) return false;

        byte[] creatureCode = image.Data(image.Segments[15]);
        var origin = new MapPosition(actor[23], actor[22]);
        var player = new MapPosition(data[0x4e23], data[0x4e22]);
        int distance = MovementRules.GetDistance(origin, player);
        byte range = creatureCode[0x00bd + actor[1] * 0x12 + 4];
        bool visible = VisibilityRules.HasLineOfSight(origin, player, point =>
            (terrainDefinitions[0xf6 + data[0x0cf2 + (point.Y * 64 + point.X) * 3] * 4] & 0x40) == 0);
        ushort flags = ItemStore.Word(actor, 10);
        if ((flags & 0x201) == 0 && distance < range && visible)
        {
            RandomStep wake = EpisodeTwoRandomRules.Next(ItemStore.Read32(data, 0x4fca), 2);
            ItemStore.Put32(data, 0x4fca, wake.State);
            if (wake.Value != 0) actor[10] |= 1;
        }

        if (BinaryPrimitives.ReadUInt32LittleEndian(actor.AsSpan(14)) >= now || (actor[10] & 1) == 0)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(actor.AsSpan(14), now);
            return true;
        }

        actor[26] = 0;
        bool inViewport = origin.X >= BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x3d92)) &&
            origin.X <= BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x4ee4)) &&
            origin.Y >= BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x4cee)) &&
            origin.Y <= BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x3d06));
        ushort counter = ItemStore.Word(actor, 30);
        if (distance < range && visible && (inViewport || (actor[10] & 0x80) != 0) && counter != 0)
        {
            RandomStep attack = EpisodeTwoRandomRules.Next(ItemStore.Read32(data, 0x4fca), 3);
            ItemStore.Put32(data, 0x4fca, attack.State);
            if (attack.Value != 0)
            {
                EpisodeTwoCreatureAttackActions.RunDescriptor(data, actor, image, messages, GeneratedManticoreSpike);
                ItemStore.Put(actor, 30, unchecked((ushort)(counter - 1)));
                active = true;
                return true;
            }
        }

        active = RunGeneratedDefaultActor(data, stagedWorld, items, actor, actorTarget, now, messages);
        return active;
    }

    bool IsCapturedEvilWarriorAdjacentShadow(byte[] data, byte[] actor, uint due, uint now) =>
        image.Sha256 == EpisodeTwoGeneratedPlayerMeleeActions.SourceHash && actor.Length == 38 && actor[1] == 83 &&
        ItemStore.Word(actor, 10) == 0x000f && actor[23] == 20 && actor[22] == 8 && due == 0x33 && now == 0x33 &&
        (data[0x4e23] == 20 && data[0x4e22] == 2 || data[0x4e23] == 18 && data[0x4e22] == 1) &&
        Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0x0cf2, 0x3000))) == "4fb22a008e2912425e8553130d424b39e27cfd9fc2bbc66fb26e8aa8eb4e8f1d";

    bool IsC2ThiefEmptySelectorCandidate(byte[] data, byte[] actor, uint due, uint now)
    {
        // shortcut: captured empty-mask states0-3 at low health and0-7 at high health; expand with further native traces.
        ushort selectorState = ItemStore.Word(actor, 30);
        short health = unchecked((short)ItemStore.Word(actor, 2));
        if (actor[1] != 0 || (actor[10] & 1) == 0 || due >= now ||
            selectorState > 7 || health < 25 && (selectorState & 4) != 0 || ItemStore.Word(actor, 32) is 0 or >= 10)
            return false;

        var origin = new MapPosition(actor[23], actor[22]);
        var player = new MapPosition(data[0x4e23], data[0x4e22]);
        byte range = image.Data(image.Segments[15])[0x00bd + 4];
        if (MovementRules.GetDistance(origin, player) >= range || !VisibilityRules.HasLineOfSight(origin, player, point =>
                (terrainDefinitions[0xf6 + data[0x0cf2 + (point.Y * 64 + point.X) * 3] * 4] & 0x40) == 0))
            return false;

        bool viewport = origin.X >= BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x3d84)) &&
            origin.X <= BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x4dde)) &&
            origin.Y >= BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x4be8)) &&
            origin.Y <= BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x3cf6));
        return viewport || (actor[10] & 0x80) != 0;
    }

    static bool IsRecoveredC2ThiefCommonTurn(byte[] actor) =>
        actor[1] == 0 && (ItemStore.Word(actor, 10) & 0x201) == 1 &&
        ItemStore.Word(actor, 32) is 0 or >= 10;

    bool IsC2ThiefCounterAction(byte[] data, byte[] actor)
    {
        var origin = new MapPosition(actor[23], actor[22]);
        var player = new MapPosition(data[0x4e23], data[0x4e22]);
        byte range = image.Data(image.Segments[15])[0x00bd + 4];
        if (MovementRules.GetDistance(origin, player) >= range || !VisibilityRules.HasLineOfSight(origin, player, point =>
                (terrainDefinitions[0xf6 + data[0x0cf2 + (point.Y * 64 + point.X) * 3] * 4] & 0x40) == 0))
            return false;
        bool inViewport = origin.X >= BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x3d92)) &&
            origin.X <= BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x4ee4)) &&
            origin.Y >= BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x4cee)) &&
            origin.Y <= BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x3d06));
        return inViewport || (actor[10] & 0x80) != 0;
    }

    static bool IsRecoveredC2ThiefSummonClockOnlyTurn(byte[] actor) =>
        actor[1] == 0 && (ItemStore.Word(actor, 10) & 0x201) == 1 &&
        ItemStore.Word(actor, 30) is 0x400 or 0x800 && ItemStore.Word(actor, 32) is > 0 and < 10;

    bool RunRecoveredC2ThiefTeleportAction(byte[] data, RecoveredEpisodeTwoStartWorld stagedWorld,
        ItemStore items, byte[] actor, uint now, List<string> messages, ref bool defaultFallback)
    {
        ushort state = ItemStore.Word(actor, 30), actionCounter = ItemStore.Word(actor, 32);
        if (actor[1] != 0 || (actor[10] & 1) == 0 || actionCounter is 0 or >= 10 ||
            unchecked((short)ItemStore.Word(actor, 2)) >= 10 || (state & 0x100) == 0 ||
            (state & 0x200) != 0 || BinaryPrimitives.ReadUInt32LittleEndian(actor.AsSpan(14)) >= now)
            return false;

        var origin = new MapPosition(actor[23], actor[22]);
        var player = new MapPosition(data[0x4e23], data[0x4e22]);
        int distance = MovementRules.GetDistance(origin, player);
        byte[] creatureCode = image.Data(image.Segments[15]);
        byte range = creatureCode[0x00bd + 4];
        bool visible = distance < range && VisibilityRules.HasLineOfSight(origin, player, point =>
            (terrainDefinitions[0xf6 + data[0x0cf2 + (point.Y * 64 + point.X) * 3] * 4] & 0x40) == 0);
        bool viewport = origin.X >= BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x3d84)) &&
            origin.X <= BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x4dde)) &&
            origin.Y >= BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x4be8)) &&
            origin.Y <= BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x3cf6));
        if (!visible || !(viewport || (actor[10] & 0x80) != 0)) return false;

        RandomStep roll = EpisodeTwoRandomRules.Next(ItemStore.Read32(data, 0x4fca), 4);
        if (roll.Value == 0)
        {
            ItemStore.Put32(data, 0x4fca, roll.State);
            defaultFallback = true;
            return false;
        }
        uint relocationRandom = roll.State;
        (int x, int y) = EpisodeTwoTeleportRules.FindDestination(data, tileDefinitions, tileCategories,
            stagedWorld.MapObjects, actor[23], actor[22], ref relocationRandom, generatedDungeon: true);
        actor[26] = 0;
        if (!RelocateGeneratedActorToEmptyCell(data, stagedWorld, items, actor, new((short)x, (short)y), now)) return false;
        ItemStore.Put32(data, 0x4fca, relocationRandom);
        ItemStore.Put(actor, 32, (ushort)(actionCounter - 1));
        ushort nameId = (ushort)(ItemStore.Word(creatureCode, 0x0c32) & 0x3fff);
        ushort actionId = ItemStore.Word(creatureCode, 0x0ad8 + 16);
        messages.Add($"The {OriginalTextRecovery.Read(image, nameId)} casts {OriginalTextRecovery.Read(image, actionId)}!");
        return true;
    }

    bool RunRecoveredC2ThiefPhaseDoorAction(byte[] data, RecoveredEpisodeTwoStartWorld stagedWorld,
        ItemStore items, byte[] actor, uint now, List<string> messages, ref bool defaultFallback)
    {
        ushort state = ItemStore.Word(actor, 30), actionCounter = ItemStore.Word(actor, 32);
        int health = unchecked((short)ItemStore.Word(actor, 2));
        if (actor[1] != 0 || (actor[10] & 1) == 0 || actionCounter is 0 or >= 10 ||
            health >= 25 || health < 10 && (state & 0x100) != 0 || (state & 0x208) != 8 ||
            BinaryPrimitives.ReadUInt32LittleEndian(actor.AsSpan(14)) >= now)
            return false;

        var origin = new MapPosition(actor[23], actor[22]);
        var player = new MapPosition(data[0x4e23], data[0x4e22]);
        int distance = MovementRules.GetDistance(origin, player);
        if (distance != 1 && (distance != 2 || state != 8)) return false;
        byte[] creatureCode = image.Data(image.Segments[15]);
        byte range = creatureCode[0x00bd + 4];
        bool visible = MovementRules.GetDistance(origin, player) < range && VisibilityRules.HasLineOfSight(origin, player, point =>
            (terrainDefinitions[0xf6 + data[0x0cf2 + (point.Y * 64 + point.X) * 3] * 4] & 0x40) == 0);
        bool viewport = origin.X >= BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x3d84)) &&
            origin.X <= BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x4dde)) &&
            origin.Y >= BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x4be8)) &&
            origin.Y <= BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x3cf6));
        if (!visible || !(viewport || (actor[10] & 0x80) != 0)) return false;

        RandomStep roll = EpisodeTwoRandomRules.Next(ItemStore.Read32(data, 0x4fca), 4);
        if (roll.Value == 0)
        {
            ItemStore.Put32(data, 0x4fca, roll.State);
            defaultFallback = true;
            return false;
        }
        uint relocationRandom = roll.State;
        if (distance == 2)
        {
            RandomStep selector = EpisodeTwoRandomRules.Next(relocationRandom, 1);
            if (selector.Value != 0) return false;
            relocationRandom = selector.State;
        }
        MapPosition destination = FindRecoveredC2ThiefPhaseDoorDestination(data, stagedWorld, origin, ref relocationRandom);
        actor[26] = 0;
        if (!RelocateGeneratedActorToEmptyCell(data, stagedWorld, items, actor, destination, now)) return false;
        ItemStore.Put32(data, 0x4fca, relocationRandom);
        ItemStore.Put(actor, 32, (ushort)(actionCounter - 1));
        ushort nameId = (ushort)(ItemStore.Word(creatureCode, 0x0c32) & 0x3fff);
        ushort actionId = ItemStore.Word(creatureCode, 0x0ad8 + 6);
        messages.Add($"The {OriginalTextRecovery.Read(image, nameId)} casts {OriginalTextRecovery.Read(image, actionId)}!");
        return true;
    }

    MapPosition FindRecoveredC2ThiefPhaseDoorDestination(byte[] data, RecoveredEpisodeTwoStartWorld stagedWorld,
        MapPosition origin, ref uint random)
    {
        int width = Word(data, 0x038a), height = Word(data, 0x0388);
        ushort left = checked((ushort)Math.Max(0, origin.X - 10));
        ushort top = checked((ushort)Math.Max(0, origin.Y - 10));
        ushort right = checked((ushort)Math.Min(width, origin.X + 10));
        ushort bottom = checked((ushort)Math.Min(height, origin.Y + 10));
        MapPosition? last = null;
        for (int attempt = 0; attempt < 9; attempt++)
        {
            MapPosition? candidate = EpisodeTwoRoomSpawnRules.Find(data, terrainDefinitions, 13,
                left, top, right, bottom, Resolve, ref random);
            candidate ??= EpisodeTwoRoomSpawnRules.FindRandom(data, terrainDefinitions, 13, Resolve, ref random);
            if (candidate is not MapPosition point)
                throw new NotSupportedException("C2 species-zero Wizard Phase Door could not find a recovered map destination.");
            last = point;
            if (MovementRules.GetDistance(origin, point) > 4) return point;
        }
        return last!.Value;

        MapObjectRecord Resolve(byte index)
        {
            if (!stagedWorld.MapObjects.TryGetValue(index, out byte[]? record) ||
                !stagedWorld.ObjectHandles.TryGetValue(index, out ushort handle) ||
                Word(data, 0x4a66 + index * 2) != handle)
                throw new NotSupportedException("C2 species-zero Wizard Phase Door candidate references an unresolved map object.");
            return new(Word(record, 0), Word(record, 2), record[4], record[5], Word(record, 6));
        }
    }

    bool RunRecoveredC2ThiefSlowAction(byte[] data, ItemStore items, byte[] actor, uint now, List<string> messages,
        ref bool defaultFallback)
    {
        ushort state = ItemStore.Word(actor, 30), actionCounter = ItemStore.Word(actor, 32);
        if (actor[1] != 0 || (actor[10] & 1) == 0 || actionCounter is 0 or >= 10 || (state & 0x200) == 0 ||
            BinaryPrimitives.ReadUInt32LittleEndian(actor.AsSpan(14)) >= now)
            return false;

        var origin = new MapPosition(actor[23], actor[22]);
        var player = new MapPosition(data[0x4e23], data[0x4e22]);
        int distance = MovementRules.GetDistance(origin, player);
        byte[] creatureCode = image.Data(image.Segments[15]);
        byte range = creatureCode[0x00bd + 4];
        bool visible = distance < range && VisibilityRules.HasLineOfSight(origin, player, point =>
            (terrainDefinitions[0xf6 + data[0x0cf2 + (point.Y * 64 + point.X) * 3] * 4] & 0x40) == 0);
        bool viewport = origin.X >= BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x3d84)) &&
            origin.X <= BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x4dde)) &&
            origin.Y >= BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x4be8)) &&
            origin.Y <= BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x3cf6));
        if (!visible || !(viewport || (actor[10] & 0x80) != 0)) return false;

        RandomStep roll = EpisodeTwoRandomRules.Next(ItemStore.Read32(data, 0x4fca), 4);
        if (roll.Value == 0)
        {
            ItemStore.Put32(data, 0x4fca, roll.State);
            defaultFallback = true;
            return false;
        }
        ItemStore.Put32(data, 0x4fca, roll.State);
        ItemStore.Put(data, 0x4e1c, unchecked((ushort)(ItemStore.Word(data, 0x4e1c) + 50)));
        PlayerExpiryQueue.InsertEpisodeTwoFastness(data, items, 10);
        ushort nameId = (ushort)(ItemStore.Word(creatureCode, 0x0c32) & 0x3fff);
        ushort actionId = ItemStore.Word(creatureCode, 0x0ad8 + 18);
        messages.Add($"The {OriginalTextRecovery.Read(image, nameId)} casts {OriginalTextRecovery.Read(image, actionId)}!");
        messages.Add(OriginalTextRecovery.Read(image, 0x2b9));
        actor[26] = 0;
        actor[31] &= 0xfd;
        ItemStore.Put(actor, 32, (ushort)(actionCounter - 1));
        uint delay = (uint)Math.Max(1, (actor[7] * 50 & 0xffff) / actor[6]);
        BinaryPrimitives.WriteUInt32LittleEndian(actor.AsSpan(14), unchecked(
            BinaryPrimitives.ReadUInt32LittleEndian(actor.AsSpan(14)) + delay));
        return true;
    }

    bool RunRecoveredC2ThiefHealAction(byte[] data, byte[] actor, uint now, List<string> messages,
        ref bool defaultFallback)
    {
        ushort state = ItemStore.Word(actor, 30);
        short health = unchecked((short)ItemStore.Word(actor, 2));
        short maximum = unchecked((short)ItemStore.Word(actor, 4));
        if (actor[1] != 0 || (ItemStore.Word(actor, 10) & 0x201) != 1 ||
            ItemStore.Word(actor, 32) is 0 or >= 10 ||
            health >= 25 || maximum <= health ||
            actor[6] == 0 || BinaryPrimitives.ReadUInt32LittleEndian(actor.AsSpan(14)) >= now)
            return false;

        var origin = new MapPosition(actor[23], actor[22]);
        var player = new MapPosition(data[0x4e23], data[0x4e22]);
        int distance = MovementRules.GetDistance(origin, player);
        int action = distance == 1 && (state & 8) != 0 ? 0 :
            (state & 0x80) != 0 ? 7 : (state & 4) != 0 ? 2 : 0;
        if ((state & 0x200) != 0 || action == 0) return false;
        byte[] creatureCode = image.Data(image.Segments[15]);
        byte range = creatureCode[0x00bd + 4];
        bool visible = distance < range && VisibilityRules.HasLineOfSight(origin, player, point =>
            (terrainDefinitions[0xf6 + data[0x0cf2 + (point.Y * 64 + point.X) * 3] * 4] & 0x40) == 0);
        bool viewport = origin.X >= BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x3d84)) &&
            origin.X <= BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x4dde)) &&
            origin.Y >= BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x4be8)) &&
            origin.Y <= BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x3cf6));
        if (!visible || !(viewport || (actor[10] & 0x80) != 0) ||
            distance == 1 && (state & 8) != 0)
            return false;

        uint random = ItemStore.Read32(data, 0x4fca);
        RandomStep roll = EpisodeTwoRandomRules.Next(random, 4);
        if (roll.Value == 0)
        {
            ItemStore.Put32(data, 0x4fca, roll.State);
            defaultFallback = true;
            return false;
        }

        ushort messageId = ItemStore.Word(creatureCode, 0x0ad8 + 2 * action);
        if (messageId != (action == 2 ? 0x0200 : 0x028b)) return false;
        messages.Add(action == 2 ? "The Wizard casts Heal Minor Wounds!" : "The Wizard casts Heal Medium Wounds!");
        actor[26] = 0;
        short scaledMaximum = action == 2 ? maximum : unchecked((short)(maximum << 1));
        short amount = (short)Math.Max(action == 2 ? 8 : 16, scaledMaximum / 5);
        short missing = unchecked((short)(maximum - health));
        short healing = amount < missing ? amount : missing;
        ItemStore.Put(actor, 2, unchecked((ushort)(health + healing)));
        ItemStore.Put(actor, 32, (ushort)(ItemStore.Word(actor, 32) - 1));
        uint delay = (uint)Math.Max(1, (actor[7] * 50 & 0xffff) / actor[6]);
        BinaryPrimitives.WriteUInt32LittleEndian(actor.AsSpan(14), unchecked(
            BinaryPrimitives.ReadUInt32LittleEndian(actor.AsSpan(14)) + delay));
        ItemStore.Put32(data, 0x4fca, roll.State);
        return true;
    }

    bool RunRecoveredC2ThiefSummonAction(byte[] data, RecoveredEpisodeTwoStartWorld stagedWorld,
        ItemStore items, byte[] actor, uint now, List<string> messages)
    {
        ushort state = ItemStore.Word(actor, 30), actionCounter = ItemStore.Word(actor, 32);
        if (actor[1] != 0 || (actor[10] & 1) == 0 || actionCounter is 0 or >= 10 ||
            state is not (0x400 or 0x800) || BinaryPrimitives.ReadUInt32LittleEndian(actor.AsSpan(14)) >= now)
            return false;
        int action = state == 0x400 ? 10 : 11;

        var origin = new MapPosition(actor[23], actor[22]);
        var player = new MapPosition(data[0x4e23], data[0x4e22]);
        int distance = MovementRules.GetDistance(origin, player);
        byte[] creatureCode = image.Data(image.Segments[15]);
        byte range = creatureCode[0x00bd + 4];
        bool visible = distance < range && VisibilityRules.HasLineOfSight(origin, player, point =>
            (terrainDefinitions[0xf6 + data[0x0cf2 + (point.Y * 64 + point.X) * 3] * 4] & 0x40) == 0);
        bool viewport = origin.X >= BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x3d84)) &&
            origin.X <= BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x4dde)) &&
            origin.Y >= BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x4be8)) &&
            origin.Y <= BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x3cf6));
        if (!visible || !(viewport || (actor[10] & 0x80) != 0)) return false;

        uint random = ItemStore.Read32(data, 0x4fca);
        RandomStep roll = EpisodeTwoRandomRules.Next(random, 4);
        if (roll.Value == 0) return false;
        RandomStep selected = EpisodeTwoRandomRules.Next(roll.State, 1);
        if (selected.Value != 0) throw new InvalidDataException("C2 Wizard summon one-bit selector returned a nonzero index.");
        random = selected.State;
        MapPosition? destination = EpisodeTwoRoomSpawnRules.FindAdjacent(data, terrainDefinitions, 5, Resolve);
        destination ??= EpisodeTwoRoomSpawnRules.FindRandom(data, terrainDefinitions, 5, Resolve, ref random);
        if (destination is not MapPosition point)
            throw new NotSupportedException("C2 Wizard summon has no recovered passable destination.");

        byte[] templates = image.Data(image.Segments[16]);
        ushort templateIndex = 0, createGroup = 1;
        if (action == 11)
        {
            const ushort group = 9;
            ushort count = Word(templates, 0x045c + group * 2);
            ushort first = Word(templates, 0x0f7a + group * 2);
            if (count == 0 || creatureCode.Length < 0x0c32 + 2 * (first + count))
                throw new NotSupportedException("C2 Summon Undead group-nine selection table is incomplete.");
            createGroup = group;
            for (int attempts = 0; attempts < count; attempts++)
            {
                RandomStep candidate = EpisodeTwoRandomRules.Next(random, count);
                random = candidate.State;
                templateIndex = (ushort)(first + candidate.Value);
                if ((Word(creatureCode, 0x0c32 + templateIndex * 2) & 0x3fff) != 0) break;
                if (attempts == count - 1)
                    throw new NotSupportedException("C2 Summon Undead has no recovered valid group-nine template.");
            }
        }

        int templateOffset = Word(templates, 0x11b8 + templateIndex * 2);
        if (templateOffset == 0 || templateOffset + 34 > templates.Length ||
            action == 10 && templates[templateOffset + 1] != 0)
            throw new NotSupportedException($"C2 Wizard summon template index {templateIndex} is not recovered.");
        int templateLength = 34 + templates[templateOffset + 18] * 4;
        if (templateOffset + templateLength > templates.Length) throw new InvalidDataException("C2 Wizard template is truncated.");
        byte[] itemDefinitions = image.Data(image.Segments[11]);
        byte[] kindTables = image.Data(image.Segments[10]);
        byte[] spellPrices = image.Data(image.Segments[27]);
        byte[] contributionTables = image.Data(image.Segments[12]);
        ushort level = Word(data, 0x0096);
        ushort depth = Word(data, 0x3d98 + level * 0x24);
        ushort summoned = EntityCreationRules.Create(templates.AsSpan(templateOffset, templateLength), createGroup, depth,
            Word(data, 0x4c60), Word(data, 0x00a8), now, itemDefinitions, ref random,
            items.Allocate, items.CreateContainer, (container, child) => items.Append(container, child, false), items.Free,
            createGeneratedItem: (ShopItemRequest request, ref uint stateRandom) =>
                EpisodeTwoDungeonContainerPopulationBuilder.CreateItem(request.Kind, request.Mode, request.Level,
                    itemDefinitions, data, spellPrices, kindTables, contributionTables, items, ref stateRandom,
                    request.Subtype),
            randomStep: EpisodeTwoRandomRules.Next,
            createCurrencyItem: (int denomination, ushort worldLevel, ref uint stateRandom) =>
                EpisodeTwoCurrencyFactoryRules.Create(denomination, worldLevel, data, itemDefinitions, ref stateRandom),
            genericSpeciesZeroLoot: action == 10);
        if (summoned == 0) throw new NotSupportedException("C2 Wizard summon creature allocation failed.");

        byte[] entity = items.Record(summoned);
        entity[10] |= 1;
        entity[21] = 0xff;
        entity[22] = checked((byte)point.Y);
        entity[23] = checked((byte)point.X);
        if (entity[6] == 0) throw new NotSupportedException("C2 Summon Monster has a zero movement divisor.");
        uint delay = Math.Max(1, (uint)entity[7] * 50 / entity[6]);
        ItemStore.Put32(entity, 14, unchecked(ItemStore.Read32(entity, 14) + delay));

        int cell = 0x0cf2 + (point.Y * 64 + point.X) * 3;
        byte objectIndex = data[cell + 2];
        byte[] mapObject;
        if (objectIndex == 0)
        {
            var occupied = new bool[256];
            foreach (byte index in stagedWorld.MapObjects.Keys) occupied[index] = true;
            objectIndex = MapObjectAllocation.FindFreeSlot(occupied);
            if (objectIndex == 0) throw new NotSupportedException("C2 Summon Monster map-object slots are exhausted.");
            mapObject = new byte[8];
            ushort objectHandle = items.Allocate(mapObject);
            ((Dictionary<byte, byte[]>)stagedWorld.MapObjects).Add(objectIndex, mapObject);
            ((Dictionary<byte, ushort>)stagedWorld.ObjectHandles).Add(objectIndex, objectHandle);
            ItemStore.Put(data, 0x4a66 + objectIndex * 2, objectHandle);
            data[cell + 2] = objectIndex;
        }
        else if (!stagedWorld.MapObjects.TryGetValue(objectIndex, out mapObject!) ||
                 !stagedWorld.ObjectHandles.ContainsKey(objectIndex))
            throw new InvalidDataException("C2 Summon Monster destination object is unresolved.");
        ItemStore.Put(mapObject, 0, summoned);
        mapObject.CopyTo(items.Record(stagedWorld.ObjectHandles[objectIndex]), 0);
        items.RegisterEntity(summoned);

        actor[26] = 0;
        ItemStore.Put(actor, 32, (ushort)(actionCounter - 1));
        uint actorDelay = (uint)Math.Max(1, (actor[7] * 50 & 0xffff) / actor[6]);
        ItemStore.Put32(actor, 14, unchecked(ItemStore.Read32(actor, 14) + actorDelay));
        ItemStore.Put32(data, 0x4fca, random);
        ushort nameId = (ushort)(ItemStore.Word(creatureCode, 0x0c32) & 0x3fff);
        ushort actionId = ItemStore.Word(creatureCode, 0x0ad8 + 2 * action);
        messages.Add($"The {OriginalTextRecovery.Read(image, nameId)} casts {OriginalTextRecovery.Read(image, actionId)}!");
        return true;

        MapObjectRecord Resolve(byte index)
        {
            if (!stagedWorld.MapObjects.TryGetValue(index, out byte[]? record) ||
                !stagedWorld.ObjectHandles.TryGetValue(index, out ushort handle) ||
                Word(data, 0x4a66 + index * 2) != handle)
                throw new NotSupportedException("C2 Summon Monster candidate references an unresolved map object.");
            return new(Word(record, 0), Word(record, 2), record[4], record[5], Word(record, 6));
        }
    }

    bool RunRecoveredC2ThiefBoltAction(byte[] data, byte[] actor, uint now, List<string> messages,
        out bool defaultFallback)
    {
        defaultFallback = false;
        ushort state = ItemStore.Word(actor, 30), actionCounter = ItemStore.Word(actor, 32);
        int action = state switch { 0x10 => 4, 0x20 => 5, 0x40 => 6, _ => 0 };
        if (actor[1] != 0 || (ItemStore.Word(actor, 10) & 0x201) != 1 || action == 0 ||
            actionCounter is 0 or >= 10 || ItemStore.Word(actor, 2) < 25 ||
            BinaryPrimitives.ReadUInt32LittleEndian(actor.AsSpan(14)) >= now)
            return false;

        var origin = new MapPosition(actor[23], actor[22]);
        var player = new MapPosition(data[0x4e23], data[0x4e22]);
        byte[] creatureCode = image.Data(image.Segments[15]);
        if (MovementRules.GetDistance(origin, player) >= creatureCode[0x00bd + 4] ||
            !VisibilityRules.HasLineOfSight(origin, player, point =>
                (terrainDefinitions[0xf6 + data[0x0cf2 + (point.Y * 64 + point.X) * 3] * 4] & 0x40) == 0))
            return false;
        bool viewport = origin.X >= BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x3d84)) &&
            origin.X <= BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x4dde)) &&
            origin.Y >= BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x4be8)) &&
            origin.Y <= BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x3cf6));
        if (!viewport && (actor[10] & 0x80) == 0) return false;

        RandomStep cast = EpisodeTwoRandomRules.Next(ItemStore.Read32(data, 0x4fca), 4);
        ItemStore.Put32(data, 0x4fca, cast.State);
        if (cast.Value == 0)
        {
            defaultFallback = true;
            return false;
        }
        RandomStep selector = EpisodeTwoRandomRules.Next(cast.State, 1);
        ItemStore.Put32(data, 0x4fca, selector.State);
        if (selector.Value != 0) throw new InvalidDataException("C2 Wizard bolt selector chose outside its single recovered action.");

        ushort messageId = (ushort)(0x206 + action);
        ushort mana = unchecked((ushort)(ItemStore.Word(data, 0x4e02) - (action switch { 4 => 8, 5 => 10, _ => 12 })));
        ItemStore.Put(data, 0x4e02, mana);
        if (unchecked((short)mana) < 1)
        {
            data[0x4fce] = 4;
            byte[] reason = Encoding.Latin1.GetBytes(DeathTextRecovery.ReadReason(image, messageId) + "\0");
            data.AsSpan(0x4e94, 80).Clear();
            reason.CopyTo(data.AsSpan(0x4e94));
        }
        data[0x4e2e] = unchecked((byte)(data[0x4e2e] - 10));
        messages.Add(EpisodeTwoCreatureAttackTextRecovery.ReadWizardSpell(image, actor[1], messageId));
        ItemStore.Put(actor, 26, 0);
        ItemStore.Put(actor, 32, (ushort)(actionCounter - 1));
        uint delay = Math.Max(1, (uint)actor[7] * 50 / actor[6]);
        ItemStore.Put32(actor, 14, unchecked(ItemStore.Read32(actor, 14) + delay));
        return true;
    }

    static bool IsCapturedSpecies65ClockOnlyTurn(byte[] data, byte[] actor, uint due, uint now)
    {
        if (actor[1] != 65 || actor[10] != 0x05 || due >= now) return false;
        int distance = MovementRules.GetDistance(new(actor[23], actor[22]), new(data[0x4e23], data[0x4e22]));
        return distance >= 2;
    }

    static bool IsCapturedGeneratedRandomMove(byte[] data, byte[] actor)
    {
        if (actor[1] is not (19 or 20 or 31 or 53 or 73 or 83 or 104 or 115) &&
            !(Word(data, 0x0096) == 6 && actor[1] is 99 or 106) ||
            actor[24] != 0xff || actor[25] != 0xff) return false;
        int cell = 0x0cf2 + (actor[22] * 64 + actor[23]) * 3;
        return actor[21] == 0xff || (data[cell + 1] & 0x20) != 0;
    }

    static bool IsCapturedGeneratedWanderMove(byte[] actor) =>
        (actor[1] is 31 or 53 or 83) && actor[21] <= 7 && actor[24] == 0xff && actor[25] == 0xff;

    static bool IsCapturedLevelSixNinthFrontier(string dataHash, string heapHash) => heapHash ==
        "534556e8fdf1e29ca2cabe403b912b2b063117c8145bd5bfe67290517d261230" && dataHash is
        "dfb477cc9964ee42f6f7d8be6ee469e272b88066a2875b85819d9715a5a3ffab" or
        "c9a1ef8869d489218a8edc7c2a6a5ac4da4261d7b6e3b493ea920928ecb97ba4" or
        "07e8b484228f3d27cfa27884045a4a5d1f850c2d8360708b7b412a5146e02b1b";

    static bool IsCapturedLevelSixTenthFrontier(string dataHash, string heapHash) => (dataHash, heapHash) is
        ("08cc2eacc92bc8c7157678b7907d903229be7808101d1f5703944e5177c2710d", "ee2087b16a5d7e48ea19530e091fe8cdc41fc51900a2fccd5e4447647f27f6cb") or
        ("afe9501d6dc27adba022aa23ff30d17455e9f9038c871e89928e1010abf9de47", "ee2087b16a5d7e48ea19530e091fe8cdc41fc51900a2fccd5e4447647f27f6cb") or
        ("b518353d550e0829ead283965bb9eebced4f16b4c006de871dfd368e911b4b63", "7252d67f20ede1264b4b8d995536bc61485aaf395f87e8e32d9d3ea7e3765537") or
        ("7b5bcdf13a4b5458f02bd7ce000251bf074245ad1636edfb37d9c1454d2df479", "7252d67f20ede1264b4b8d995536bc61485aaf395f87e8e32d9d3ea7e3765537") or
        ("95126886387137abb8922e5318060a49fd7b4cf34dab03b48cceb5f3115e89c5", "ee2087b16a5d7e48ea19530e091fe8cdc41fc51900a2fccd5e4447647f27f6cb") or
        ("d07cbb68c267dd478d86e88af1c47e6961305c6afda645f10f9843e6306a4f3c", "7252d67f20ede1264b4b8d995536bc61485aaf395f87e8e32d9d3ea7e3765537") or
        ("a0522b2a93ff91d1342b1ffc01b554c40ca310cf46f6df8a32d1454a18283074", "7252d67f20ede1264b4b8d995536bc61485aaf395f87e8e32d9d3ea7e3765537") or
        ("4e65a7a87747beeccb7e6a7825d43abbe33f141ecdc48433d9e7af58e33017d6", "7252d67f20ede1264b4b8d995536bc61485aaf395f87e8e32d9d3ea7e3765537") or
        ("9bc805426c06b1f4cef6541c23db4cafe68fd039c1a173e88f13ba6bf5cbd4e7", "7252d67f20ede1264b4b8d995536bc61485aaf395f87e8e32d9d3ea7e3765537") or
        ("5e769c8116264f6b5ccc5d096b2563681f3167c5b4c6614c2b683450337ebf28", "4566d1b4d39b454c3a988128bdd7ebfd2ff785e408b167ab94cdffbfb0f7a083") or
        ("13078b1a2f1a464895a41dda24bdb7fbcad4bf0194c98a4b0d8363b0c6ee76d7", "4566d1b4d39b454c3a988128bdd7ebfd2ff785e408b167ab94cdffbfb0f7a083") or
        ("c53405fb0a78704351681d1fe368596e1c47ec5f680176313f1b8eaf36085659", "4566d1b4d39b454c3a988128bdd7ebfd2ff785e408b167ab94cdffbfb0f7a083") or
        ("6b896dfd0e46e8aaae3910d71418e0fe8d02221fcf85cf13f032eab602330ce8", "7252d67f20ede1264b4b8d995536bc61485aaf395f87e8e32d9d3ea7e3765537") or
        ("b5a954cd37849383e79a2f8fca227ec9fbd021671cf033014e156a6d219600a6", "ee2087b16a5d7e48ea19530e091fe8cdc41fc51900a2fccd5e4447647f27f6cb") or
        ("51bdcabda39625994e7bf418b4a9e132af2faab15d531a6fd8899909322479b5", "ee2087b16a5d7e48ea19530e091fe8cdc41fc51900a2fccd5e4447647f27f6cb") or
        ("b9bc667612b66bc26d9b12236fc09f6f0df2225b77c112eeaa682315fa0d125c", "7252d67f20ede1264b4b8d995536bc61485aaf395f87e8e32d9d3ea7e3765537") or
        ("d8a560daa48ac108429e0b5b7e38101a36ad42c9277cb9a6d7b4abb0a3d3586a", "7252d67f20ede1264b4b8d995536bc61485aaf395f87e8e32d9d3ea7e3765537") or
        ("088cc93ba3c4d48881ae9ee7c14ef8d90d820485fca1e35479f4f423350d035d", "ee2087b16a5d7e48ea19530e091fe8cdc41fc51900a2fccd5e4447647f27f6cb");

    static bool IsCapturedLevelSixEleventhFrontier(string dataHash, string heapHash) =>
        dataHash == "bf60e1dbe18d0196e5cecda72bf0ff9c45f2af22c877b04efbd60a039bece3ab" &&
        heapHash == "6ac8029d5f7816ec857b08a69fdcce37d78d984846d992c67b6e99b206c2439b";

    static bool IsCapturedLevelSixTwelfthFrontier(string dataHash, string heapHash) => (dataHash, heapHash) is
        ("ba4bc402ff470857d4d11c14a9b92789b075a1faaf5aa536d796c83141b9056a", "0681b1eeab605b015d7d2a05825079ff0b6bea6ab84ddbfaf33fcbb21b7d9ed0") or
        ("8d4452a1bd9afc6e887758b251f8fd73b7846d94b42f3057875c7f00fa05213e", "0681b1eeab605b015d7d2a05825079ff0b6bea6ab84ddbfaf33fcbb21b7d9ed0") or
        ("036c9699342bf21078eabeb67a6010457f94884463b35955519eec0cfca4fb90", "5ad30f65808571e513a0a8e512c898ba653a5697d268e98aa3c94aa5d71cd53f") or
        ("a81f8af1fb57a071e4fff7ba621dd1c617d7926343395909bb758b0af6648453", "937c1391344328e77859a087d683d20beda7ab9b71d4bf24f2d5c5d95dcd0754") or
        ("b5cc57a31863798c2d3f767035ba90ccc690b5e05ec4d5474565f38dea7fdf07", "0681b1eeab605b015d7d2a05825079ff0b6bea6ab84ddbfaf33fcbb21b7d9ed0");

    static bool IsCapturedLevelSixThirteenthFrontier(string dataHash, string heapHash) =>
        dataHash == "a5cd155fac1f3deb1ad7fa0191ae1f2259e2dda8da502e1bc52a98318b1f0f73" &&
        heapHash == "6f2fcb5ced1f33274f047b2c5a7e4c0b75d708f16664912369fb21e953d6c1ec";

    static bool IsCapturedLevelSixFourteenthFrontier(string dataHash, string heapHash) => (dataHash, heapHash) is
        ("30ed489313c78a7d789725c3e3e8ae0ee644f563b8a2086a3b917ddfeda0a2f6", "facb23342dcd544ce45e7701854be121747ce4795db5d86e47d89ee43429509a") or
        ("ac697c3302b5b9f93a5c0db7f5c3145085ae16cc842d0344faf208e153d5a251", "facb23342dcd544ce45e7701854be121747ce4795db5d86e47d89ee43429509a") or
        ("bebd776c46e5057fc64bae758f93c2a25810b4da17e902fa451914c8971e203b", "352eccae2c3e75fd5bccc8df1a874cc62ae064d8a04d15ca7fb9769843344c82") or
        ("0113db0b0268d63a5f49113400ca62f3b078b3d2b36dce483be248ea89bc99cd", "e79aa795360a1f1606e8ea07c294340d8ef45388b88722fef3753d6db04117d8") or
        ("64a6a4355abc7f4a3b26378da1b70eef844b4c5d40b846ac9802f0ddfcaef64f", "facb23342dcd544ce45e7701854be121747ce4795db5d86e47d89ee43429509a");

    static bool IsCapturedLevelSixFifteenthFrontier(string dataHash, string heapHash) => (dataHash, heapHash) is
        ("dfc240261df853b4e558164aea5a9c4b99f0031d8d96873f9455b39b8cd44dcd", "b854dfb2ea44c16b0aeb7f65ca21e643fd2ad6254948aac89afbd61972413edb") or
        ("2e51e6f7571ac9248796a3c9fadc0ec5958007dec9f7d3740df4fa1883421868", "b854dfb2ea44c16b0aeb7f65ca21e643fd2ad6254948aac89afbd61972413edb") or
        ("453bbbfd8398b5f7c22805dd15fdd8183051e5bf1e127e8e1766d94fd14c0fe9", "b854dfb2ea44c16b0aeb7f65ca21e643fd2ad6254948aac89afbd61972413edb") or
        ("001d18f6da9f9264fbb89cf4e55582266f298fa298fb98febeb1356b1635560c", "b854dfb2ea44c16b0aeb7f65ca21e643fd2ad6254948aac89afbd61972413edb") or
        ("b7bc071997d8201d4cf85a8987c1ef1872b8326e6d0fbc6e8ee0d172db1e331c", "b854dfb2ea44c16b0aeb7f65ca21e643fd2ad6254948aac89afbd61972413edb") or
        ("78fd817e02e141a3d4b5801b2d171e89916b2e39cd72584ac88012ce740aeb53", "b854dfb2ea44c16b0aeb7f65ca21e643fd2ad6254948aac89afbd61972413edb") or
        ("3d358d0fce024ec6003f5dad22ec862e6789fd110caa1e032b8dd545d90deb2f", "b854dfb2ea44c16b0aeb7f65ca21e643fd2ad6254948aac89afbd61972413edb") or
        ("fe5a4ba83de619081719c58ea67268770d0a088c32585cb22a8bbe4bdd81c188", "b854dfb2ea44c16b0aeb7f65ca21e643fd2ad6254948aac89afbd61972413edb") or
        ("b3d52656c91b1119ececfb3df0926b092f6c17318944a8e13bee0e1a244fc724", "f3f0bbc730e82c47f7f8c2b6bb33b76cca534675440808b67dbfde30e5934176") or
        ("6dc8ffafd8908c7ff217ce4321d1412d5052f2a3af7ab89bee5789f91357a12d", "969d19131a89b0537b46bedd08a30acdedfb132e08797f3f0deb9cdc00753bdc") or
        ("1a2c0392c882efe651c9f9b45758fa7ed2a6c0ae7acef8fbe065e73d23a8cfbb", "048d400f3b85d3eef29802373169b114c137f692f8ec00ccc4541c83c2ba81fb") or
        ("27731bef7b8a072cc4dd9b3bf3d31b96753527bf330bed9b8486d76c36b9d403", "3b9ae56f29aeff88ad567b971c36fe4933dc437cae8a1b1fab0ff7f8858f569f") or
        ("a6c8a4b961360ebbd2a9b18cb607abb43972595290fb5991abde70a6b92bfe66", "cee0992de4e4fd9581e402144b709eded00c2c0fedfa08863ed7f8b56ac23c59") or
        ("d2b8bfa9b7754a4496432076f007ade72846a92b5aa1761610dac5f7cf682b79", "49a4f4c1b7413757bc95c6871ddc295beec443205874c4ca742e656d3e1ad9ba") or
        ("8e2236ce6eec7392811e59e872d596785960bef78e4fbb1bba29bcfc1eaf9713", "1b7e8204d97f1ba98733c290321496a8734c96ed47371407791c10c9a94c852e") or
        ("29627a2f88db12ce314086454b9e5dcf8796ea228df7a2c7c3ab405f684fc55c", "7eb4d1277505f9d5f5effaea7a16e0b5ff4e7d0f85a0c9c0d559baa7d897dc7b") or
        ("0988f63df3e3feaa777188733f3b085fb1c49c962581c92a2fb09d4eab4ef3cc", "2ce80a8e938030445db81a25b978b8f7ad097c7c241006d94c886cf6af584485") or
        ("e759fcb3e61cad6a2db3cbe919ceb05716db991f3f31249093a7e64ced5e0f84", "39a45017f16eda465477e3f7c2203f94d6bf3fe69a4874136f61d8496b4520f0") or
        ("b91709c8a2e08b5498f2ad9d8dd1e0c95a9b480760c6b05ffb75f033760c3726", "969d19131a89b0537b46bedd08a30acdedfb132e08797f3f0deb9cdc00753bdc") or
        ("9caa37ae1ceb88ae59f11eb23b04410907d3f721a2daa424e92ba122927950b9", "048d400f3b85d3eef29802373169b114c137f692f8ec00ccc4541c83c2ba81fb") or
        ("b2e7216f145fa16c1cbcbc5b0e4c30bf82e3ae1e5442816416c9a472b738333a", "90e76f7ceb56e748eecfebc9af21c7231b17edfd9e2ea778c16654162ed22f10") or
        ("cb0904dfe426b29156ddb3a7fb4f2de1362cacc6b726f472ca31d35c61035f43", "1b7e8204d97f1ba98733c290321496a8734c96ed47371407791c10c9a94c852e") or
        ("9055bdc6fe3b9f76bfe3d1d3c8a6ae13ec7bc036c141605994f71cbd856c5f64", "7eb4d1277505f9d5f5effaea7a16e0b5ff4e7d0f85a0c9c0d559baa7d897dc7b") or
        ("a6a152660d3b5922ad6e2c7c29843679457961d1aef956c35e6a5eaa906e6b6c", "8cd805df918e226dab625d6d1c39831fab61030042335b9b56a259c1d8d3af31") or
        ("d18e373e44a733ea240f0d53f4e76068edcfbf55ee75ba2ce409d6d9f468e1c5", "b854dfb2ea44c16b0aeb7f65ca21e643fd2ad6254948aac89afbd61972413edb") or
        ("eb36dabe7c2b5ed5e0ad1915c52c3e9773af832e45bacd114396e6963e0f4936", "b854dfb2ea44c16b0aeb7f65ca21e643fd2ad6254948aac89afbd61972413edb") or
        ("fb2b33cd9fc9969d5c45909e40967f5514de8b10d6c6b0fc6fb060998d05a9ed", "b854dfb2ea44c16b0aeb7f65ca21e643fd2ad6254948aac89afbd61972413edb") or
        ("cf0150f1bb60dddd7222eef9c3b393f887132cac180a7317cc54f172663af3e2", "b854dfb2ea44c16b0aeb7f65ca21e643fd2ad6254948aac89afbd61972413edb") or
        ("f18b274321b81401ff55d89d83437f58b570e96b853aabdc8316340bcfe45cb9", "b854dfb2ea44c16b0aeb7f65ca21e643fd2ad6254948aac89afbd61972413edb");

    static bool IsCapturedLevelSixSixteenthFrontier(string dataHash, string heapHash) => (dataHash, heapHash) is
        ("2ca96ac7743d6b400f11e9a0e3189f0a4edadc52fa51f3633be2476a7a46093b", "c74a7578417e1c6ea35fe370743ad1439ba07415c9674e33897af09f71a0ac20") or
        ("f5121a25a37aca316642d6d5b6a0f758e72b808c435cffd72efaf9fb9899fa2e", "c74a7578417e1c6ea35fe370743ad1439ba07415c9674e33897af09f71a0ac20") or
        ("e96e460690344d2de32fb8257de894278dff949609e519f107217438f6392ae4", "892fb39a3f75e46f0e1053760bd8735408e83ca4ee80ae71b6f2b83fc4ff50e0") or
        ("3fd201bf25e2f84645414d57622f889ff571c3389866fa5e08857a924724bb13", "892fb39a3f75e46f0e1053760bd8735408e83ca4ee80ae71b6f2b83fc4ff50e0") or
        ("2e44594a8580fcc1fe34b5e9963a503eca3ce63922f0a599314db0c557b8ad67", "c74a7578417e1c6ea35fe370743ad1439ba07415c9674e33897af09f71a0ac20") or
        ("e16e0ccce3b8e6d1416e65bfcb98458d2bab19867a28dc02266d8313219755f9", "892fb39a3f75e46f0e1053760bd8735408e83ca4ee80ae71b6f2b83fc4ff50e0") or
        ("2e805263ba00a333a5eabd66d5f4caf5da1591fb38a0dc250a1a62c94f72f607", "892fb39a3f75e46f0e1053760bd8735408e83ca4ee80ae71b6f2b83fc4ff50e0") or
        ("75906bb34bbf3757b1e7985eec8be8177d267e93700222cf0e877c0a179e2d6c", "892fb39a3f75e46f0e1053760bd8735408e83ca4ee80ae71b6f2b83fc4ff50e0") or
        ("cfe560713bd577fb96fdfccf3461690baceb07292e77be47abcd59c12abd6d4a", "892fb39a3f75e46f0e1053760bd8735408e83ca4ee80ae71b6f2b83fc4ff50e0") or
        ("722c8baa026c3e2521f9dfcaa1c949fc8550c9d37caf2e551d1326c238518267", "9c70ebd00c1d2ce4635737ade964c5d85db92f556e5ce6a9b7bed063ce762d90") or
        ("840654a26ea5ae023e2bfcefc3cc63c76ce29af3e3bfa0d087e06dbc5f1f7e38", "be98c326244c6f43e61f2949c601afb74733796247323f37bb5543402eba113f") or
        ("24d535f69a8c63ef49be06c3a7ced7b1d605c0f9ab3d84d83c79949221c51827", "98e8d438911d8c7962b7bf209009b5e150db98ad4fea2a552b09539ec942a4e5") or
        ("aa1930720fe3b6f730860adcadfc3ff287e4d82cfa8e74e072e92efff36dacc6", "892fb39a3f75e46f0e1053760bd8735408e83ca4ee80ae71b6f2b83fc4ff50e0") or
        ("8c020a360e59b6c84cf11bb169707044bcec9bc78eb3efa78e6aebab8edabf60", "c74a7578417e1c6ea35fe370743ad1439ba07415c9674e33897af09f71a0ac20") or
        ("73815609f3ad39491b6fd2c6707bad3904dbd5f4c52940a4860c688391b50ac2", "c74a7578417e1c6ea35fe370743ad1439ba07415c9674e33897af09f71a0ac20") or
        ("c4a49cbecf9add69559b9b09e4e4b06010c4e8b41a811786477b9677be3c6787", "892fb39a3f75e46f0e1053760bd8735408e83ca4ee80ae71b6f2b83fc4ff50e0") or
        ("1860dd51f4510d82a846a0b6581d7b2b2be750d3394049b99f6494c7df732876", "892fb39a3f75e46f0e1053760bd8735408e83ca4ee80ae71b6f2b83fc4ff50e0") or
        ("7d31160531586c81836849881dc43d846d4a89a0778a1210fbc81b78776b88f0", "c74a7578417e1c6ea35fe370743ad1439ba07415c9674e33897af09f71a0ac20") or
        ("16b7deb4457ce00ed140dce954fb42cc4f2a6326f3b5e8033a3f2cb626f61d76", "c74a7578417e1c6ea35fe370743ad1439ba07415c9674e33897af09f71a0ac20") or
        ("0e7c962450393cfcffa1610309e9ff65dc89f828231f21230583d2253297f675", "892fb39a3f75e46f0e1053760bd8735408e83ca4ee80ae71b6f2b83fc4ff50e0") or
        ("467926c21028b5abe65a399d96f53c8e1b68860a91b471c131e9a0d4d8ec897c", "892fb39a3f75e46f0e1053760bd8735408e83ca4ee80ae71b6f2b83fc4ff50e0") or
        ("0f3fd65f9b307f3d12f7490ded38222cc4431e58494b6720029bb63a59d27ab2", "c74a7578417e1c6ea35fe370743ad1439ba07415c9674e33897af09f71a0ac20") or
        ("5b236783f0b925c32e11e4756c9ca660169e6d3399b2d03c5a6ca26feec6d9e3", "c74a7578417e1c6ea35fe370743ad1439ba07415c9674e33897af09f71a0ac20") or
        ("b842d537220b4c9021c646015eb4f37acf1d40450a994ab027ab9fb202649ab3", "c74a7578417e1c6ea35fe370743ad1439ba07415c9674e33897af09f71a0ac20") or
        ("d2b76f32b907d0cef74048d61b5d38fc7f563f726a1ce5f359c0365b3872baa9", "892fb39a3f75e46f0e1053760bd8735408e83ca4ee80ae71b6f2b83fc4ff50e0") or
        ("789ef902ef2f784aae70af9f6c468f1c3245c98e2fc16083870d334ffad83324", "892fb39a3f75e46f0e1053760bd8735408e83ca4ee80ae71b6f2b83fc4ff50e0") or
        ("d356abce86707fba72c15e4eeede28d8dde2e815d8b8cf8cc12367a84429710a", "892fb39a3f75e46f0e1053760bd8735408e83ca4ee80ae71b6f2b83fc4ff50e0") or
        ("c06b66c3d36f408a50bc16ca60257081e7fe06cf281e74ab4c3429f023e8bc5f", "9c70ebd00c1d2ce4635737ade964c5d85db92f556e5ce6a9b7bed063ce762d90") or
        ("95aad26714b3819435247469dc7626aef7cdb2cd22eaf8991fc6a4d70df5e286", "892fb39a3f75e46f0e1053760bd8735408e83ca4ee80ae71b6f2b83fc4ff50e0") or
        ("320d6aa03265329ad65b0f6908eeb7a83f3924d470fb0d0cbb22df2718b7d4dd", "892fb39a3f75e46f0e1053760bd8735408e83ca4ee80ae71b6f2b83fc4ff50e0") or
        ("ef38ae387a7ff431134b3112028407b934a05417a1b9185f2dedba0bbd17ddc1", "892fb39a3f75e46f0e1053760bd8735408e83ca4ee80ae71b6f2b83fc4ff50e0") or
        ("7f35888e8c5919b3641518a98fb9d7f325d4125de755bdf2eb9a6af0f4997a9b", "47c38a670006cea4decafe63cc931b8abf7879eac1dbee07867baf75860f639d") or
        ("729140ec58777cef8cd16d06c1d56cfc0573b68ee025826f58f64b3c97b022b4", "0e7494860a4aed8e3367fe976a43aad04949bba465d885f726fcac0473bc0dc6") or
        ("5e6e2548485928bfe09c518d076965e11b48302580dc51487b304fe94264c65f", "9d2f627a238d6734b6a2d1ab09c49d4dc1c50a9b9d53f4cb93408091b114af07") or
        ("b5b38f312fdd1912b91d531491652833a848ee3c5e59410d73eeeb4b215c39ea", "be98c326244c6f43e61f2949c601afb74733796247323f37bb5543402eba113f") or
        ("615ce19bf5e7e6ca2278e6403c8e8ef877e0560fbe91c27325d165dd7861b240", "42873723f82dcb25f9016d324c487a30aa1b04e0ffc82aa170230a026be1e64a") or
        ("d3c375d970bbab459d378a6995141eba9206d417185bd95c21f523cda302fda8", "892fb39a3f75e46f0e1053760bd8735408e83ca4ee80ae71b6f2b83fc4ff50e0") or
        ("448b7b7f6784282e5fe33d6436b67178e217fc2e2910c076bb7e4ca13c839929", "892fb39a3f75e46f0e1053760bd8735408e83ca4ee80ae71b6f2b83fc4ff50e0") or
        ("a0ce8b9fb425e31346eec2275b2f077d3522e9d38d04878b17b76141b470e18f", "892fb39a3f75e46f0e1053760bd8735408e83ca4ee80ae71b6f2b83fc4ff50e0") or
        ("a046e42c6c18a395af64a816c1c99c37a9c4346c65623397438806095ed1feb6", "646bca32d8a627c1989a50a6a2b7e52e824f8508683347063c340bb6378080d9") or
        ("4859cb01eddb141e90946d6a22baaab77a12a4028d84602fe90e32497b12dad4", "9d2f627a238d6734b6a2d1ab09c49d4dc1c50a9b9d53f4cb93408091b114af07") or
        ("55794e3baa885305137e86ffbdb4ea5364b721e31f65be041f9af5c816a76cdc", "be98c326244c6f43e61f2949c601afb74733796247323f37bb5543402eba113f") or
        ("e8d04ac4151afaa61991dd011ac8a1dbd244f18b39c6f728e8cd9239de734015", "98e8d438911d8c7962b7bf209009b5e150db98ad4fea2a552b09539ec942a4e5") or
        ("8fbf60f85e42c40b74302b41279bdab058f5b922530c146e30ce0881310ced4b", "892fb39a3f75e46f0e1053760bd8735408e83ca4ee80ae71b6f2b83fc4ff50e0") or
        ("fa4789c69ba3e800c0eaf17d310df27de2927b9f7a0c8fdcc743648fd7cac7ba", "892fb39a3f75e46f0e1053760bd8735408e83ca4ee80ae71b6f2b83fc4ff50e0") or
        ("2541505a365dc4209c4d0b4c812a10fc0359b256f256a9c6a3380d7b31f18e68", "892fb39a3f75e46f0e1053760bd8735408e83ca4ee80ae71b6f2b83fc4ff50e0") or
        ("4657c9096f6b1bb5f7cd7fff489290e53ec99734d64ce9249f16b2abf5203494", "9c70ebd00c1d2ce4635737ade964c5d85db92f556e5ce6a9b7bed063ce762d90") or
        ("54c31cde90c597fa937a40575248dd463a31520ca68ba90ee1f5585ee0abd78b", "be98c326244c6f43e61f2949c601afb74733796247323f37bb5543402eba113f") or
        ("f28f25f164adb6f7ea4c7a6fc3250dbddebfec09e986a84a678ea70fe12f352b", "98e8d438911d8c7962b7bf209009b5e150db98ad4fea2a552b09539ec942a4e5") or
        ("1e6839fd9d096feacd16f9771df05ed77db67038ad65946fd0a841dcebbc59b6", "892fb39a3f75e46f0e1053760bd8735408e83ca4ee80ae71b6f2b83fc4ff50e0") or
        ("84ab5b3dfe405c0b3b53ee468d2bfb99e9ec1be20e333a58356b2ee15fa22932", "dafe9fdf9ce4d60b9b4a4e229bd0dc5f14556459e4b822050f1137542072257e") or
        ("3b2e86bf91893922f58fe1bacee3e8048f6532bea2f7876b6dbf5af19a21023b", "e232ea34e7d268620077559008e33ab8e8339bb33cac5f0e0229cf76fcc69ac6") or
        ("50ebe3fb3d737c29e60357688bf32b909987ac60e9edcaf99c4c914a7763ba96", "66777195c8e3f856f75e2f0f950be8e11f5067168c8fbadccf5698098151477e") or
        ("9468f52220c4a0d6692beb00085cc7afc410af4cb2efab72a840b1ce1b96a3c1", "b5483d92e595db717dfb6d802ecc951faffd39b6985dd3d1dfeff03b75778d15") or
        ("c1f95c6c820fcb05ef73ba4896e2aa622e8466122ec2cb097a58b9d3637ec4de", "98ec8489247a1a0b52e7d4a8b44bd7d4be84e3fc16f9a5f9b977d9fac48ad5a8") or
        ("857b5e55644b1fab928b1cb216203a7e5d62879fc5bcfeb674f307ae4d695d7e", "b8abe2b6bf298130521f8522fa97a47896f53cb0e337bffbc536a60ec8dd4c9d") or
        ("3b8ae4638e8018633f71920494c9996d606f779013573d6cc5d89c01671918d1", "1f50477fe6c1136c499f44247b43bd54942b494701500455474ca3dfec85298d") or
        ("227400827d3cf9cceab985ca35c99c1d502ece64c80f1e256175acbd7efe5862", "80c241d9ec5e13fd499445b2a59313ff1d3c836cdad3b0e35c0cc20e4fc0c321") or
        ("06ca13d37621c49c60560feabf012822f0bf6d27ebca9ba3dd359e54a351a226", "e232ea34e7d268620077559008e33ab8e8339bb33cac5f0e0229cf76fcc69ac6") or
        ("710a54a7c902c55dfa2e2f04f10c6d84bb2ca4232710c39a202b58533c53b2a5", "b5483d92e595db717dfb6d802ecc951faffd39b6985dd3d1dfeff03b75778d15") or
        ("ab2dccfd8cf3d59571288df52f5591bfdf6cff8338f6d926d785f1d12dcce3bc", "98ec8489247a1a0b52e7d4a8b44bd7d4be84e3fc16f9a5f9b977d9fac48ad5a8") or
        ("eb01f3cd8de0ad659c8650c835aa93e5d6700cac99f8a67ca045e3cc66c4fad6", "6a70535a1f8f3d2e987cb58e4c053748743e1f3a052b87c0cfe0bb6ee5a2f788") or
        ("9d09f80fc0f7580bd6a93c2eaa36ba3de89aa67cbc05340d5dd353619d348a07", "dafe9fdf9ce4d60b9b4a4e229bd0dc5f14556459e4b822050f1137542072257e") or
        ("0fb7597f5f62f9b79b497b311243aa1e5a2e1bfcfe7cc7e8968f659a03a2151c", "66777195c8e3f856f75e2f0f950be8e11f5067168c8fbadccf5698098151477e") or
        ("ea83c7207aea0eb65aa99aad8600c5e4d6b12b864c16d37f7febd29f9c4c5d94", "6e9bca933893e687b4108731c2fc3474cfde12e93189123c649b574ae0410756") or
        ("a223eb2431944cb358e488ff29632e6455bf8dd0be6141eb34c4a33707c6deab", "10d0a63e9563a1fadc0bd01c30801a3951d6c7e405cb1c3a4bbb171b785aac72") or
        ("ee2c50f075160775c8ea3116b2378040edcc7eb192b712bb163f055ec6b8f049", "98ec8489247a1a0b52e7d4a8b44bd7d4be84e3fc16f9a5f9b977d9fac48ad5a8") or
        ("daf23a3ec5748915ffdbfbea9f713f8a84334e76f9d1c2b4a5ec1fb450a5fd14", "6a70535a1f8f3d2e987cb58e4c053748743e1f3a052b87c0cfe0bb6ee5a2f788") or
        ("3822f26204b0301e93d54c1e60ed5720c6fc0592b95ce7c2383ae55a2a08f4f8", "b5483d92e595db717dfb6d802ecc951faffd39b6985dd3d1dfeff03b75778d15") or
        ("b2ca7c700ccc96858da8631a4ba04182571abbed7c831a54cb81c491e387f473", "2a7707dd9e7d43af296a3da38f1e06e2d81864e7fb542ca4ecb622ceb3d71cbc") or
        ("d64c2b9afdc0aec5aab8fd5825cae99f89348a5ea63c63fada04bd7eab102b79", "40690f6c1ef6a6542aca5d1a81ed7b6450036adca32ba6e2d3979966ba2e45ec") or
        ("821c939cefa0b1a35c47bc9b1cbb9bdad2b4d4b44f5d8344d2fdfdc78494b1b9", "10d0a63e9563a1fadc0bd01c30801a3951d6c7e405cb1c3a4bbb171b785aac72") or
        ("2ee925349b1528ad108f6925a0c9e550108aefc957723bcb25a83cd08b025ade", "98ec8489247a1a0b52e7d4a8b44bd7d4be84e3fc16f9a5f9b977d9fac48ad5a8") or
        ("a3c551e05c37598eb5725da40a7bd941203b9784d4baca61f08d70e37ef17b8d", "98ec8489247a1a0b52e7d4a8b44bd7d4be84e3fc16f9a5f9b977d9fac48ad5a8") or
        ("9d9508e2a0bb58758d5e8389f11f0da1ccc93a19858f7684cd88de8775b6b870", "b5483d92e595db717dfb6d802ecc951faffd39b6985dd3d1dfeff03b75778d15") or
        ("07a933f576650b29cea1773936404412ec5230d71b28d5fc25c292fd39e89134", "6e9bca933893e687b4108731c2fc3474cfde12e93189123c649b574ae0410756") or
        ("d5a3dbf7f1c67c6640ccfb1bc659332f16a3c252b31155b1e3918978fea8f67d", "2a7707dd9e7d43af296a3da38f1e06e2d81864e7fb542ca4ecb622ceb3d71cbc") or
        ("b8e58ea9c5bbe83fe84fa64d985fa6241d197d294865d356a061046366a15dcc", "40690f6c1ef6a6542aca5d1a81ed7b6450036adca32ba6e2d3979966ba2e45ec") or
        ("5a5f249c9d9d4b49736c63dd06365fbd1e638fd7d57e1226b565e75d1670c379", "caf039e02f7a3a70fd7e5dac4c20866113a1ba29c66d01e77f606220a8b0d209") or
        ("5a4dc67a5d1eca1120c63183fbc92e9d27a86029fa3d43759b818db6a47efedc", "3efdae1dec18a8965ad74e9a381b5ef49d366347c53a6644095544fe20789033") or
        ("d6c703a898860f2dafcb9c3e2ae8b561918d2e9b77446fff79eaf075fc690e0b", "b8abe2b6bf298130521f8522fa97a47896f53cb0e337bffbc536a60ec8dd4c9d") or
        ("9d176dc8ad13e38548ff076966e0252e0d2b1c0773d1e2fbdeb1df25f2cbd84d", "b8abe2b6bf298130521f8522fa97a47896f53cb0e337bffbc536a60ec8dd4c9d") or
        ("0236a99fc5b17714db8145879f6f0a1fa9750ce4b0375d944cf609052a95f8b6", "98ec8489247a1a0b52e7d4a8b44bd7d4be84e3fc16f9a5f9b977d9fac48ad5a8") or
        ("0a80aa9e00cd0756cee5958756f88749965a69f3e18623b0ac542e4923674399", "10d0a63e9563a1fadc0bd01c30801a3951d6c7e405cb1c3a4bbb171b785aac72") or
        ("e2b5dc367cdcc1598f26bb8d2d4f52f08069fc3b9833b1009e748757304132d4", "40690f6c1ef6a6542aca5d1a81ed7b6450036adca32ba6e2d3979966ba2e45ec") or
        ("6ddaf5c77993244c32a3f6f9f49a613fbac9600a90e1f6de12ed69295cca015d", "caf039e02f7a3a70fd7e5dac4c20866113a1ba29c66d01e77f606220a8b0d209") or
        ("782b357cd71d8e985a9928f1604efe31e0365bbc7b97bac5100e1f07cb4967af", "06f16016bf38c83ff950f1faab8745f9a2ad7b2a9fed32ff9054d3b16c79f76c") or
        ("6018ffdc4844bc43489ea9c8c45bdf04c9343817dc89eacc5845084a39cb5325", "9f7d8062ce7cd23ef2f0b5bb30beb0d4cc9d968ba259e36f734786e9433f0121") or
        ("125daa17f2fafbdf09ed2a95831831255e863bb829e8235cb0a18478d309ee34", "1f50477fe6c1136c499f44247b43bd54942b494701500455474ca3dfec85298d") or
        ("70c66adba1dd742f9499c232ccc40df68200d958e98cc90484b7a28a3e8d5f4f", "6a70535a1f8f3d2e987cb58e4c053748743e1f3a052b87c0cfe0bb6ee5a2f788") or
        ("029c7096bea7f548917c7dc13b128aaea6a04ed7dac239b2b8331e66e9c168bd", "98ec8489247a1a0b52e7d4a8b44bd7d4be84e3fc16f9a5f9b977d9fac48ad5a8") or
        ("50d5d663d306165ec48ca1852588a5b30127d512121635f4b83e42e81ecbdc2e", "10d0a63e9563a1fadc0bd01c30801a3951d6c7e405cb1c3a4bbb171b785aac72") or
        ("360119b70447df1c23ee0904e9c23e396336b39984ffa7395d9ea4104ed08b53", "3efdae1dec18a8965ad74e9a381b5ef49d366347c53a6644095544fe20789033") or
        ("37c8b7e58aa822ec0f79e4408813ccd6cb55b22ab2c71329e488f15e2fb68268", "9f7d8062ce7cd23ef2f0b5bb30beb0d4cc9d968ba259e36f734786e9433f0121") or
        ("210c63592cd7dea344365b5b4f1506513bcb13e9d9c9045b4dd71b4b7af72f55", "09c129558441ef36d7f38c349bf3db33a63a9066683431350608ea067c0340a6") or
        ("a58b95f22bd78d1f36dfa5da74d8367ceab454390c396370fe80614163f5ad8d", "80c241d9ec5e13fd499445b2a59313ff1d3c836cdad3b0e35c0cc20e4fc0c321") or
        ("d815d269de5aed38d2fc5ffdb7d33ddb5d812df94fc2dfaa1ca30befdb88a9e7", "dafe9fdf9ce4d60b9b4a4e229bd0dc5f14556459e4b822050f1137542072257e") or
        ("3571471e9f35c9a65c087df77ef2e1ff7ef85d64aa03a00c9468d025e2f8771c", "6a70535a1f8f3d2e987cb58e4c053748743e1f3a052b87c0cfe0bb6ee5a2f788") or
        ("3bec43a55af7c89cefe8ff9d1ef527f6ebf97041995c99208cd09e5413504e75", "98ec8489247a1a0b52e7d4a8b44bd7d4be84e3fc16f9a5f9b977d9fac48ad5a8") or
        ("0cad9bfc49dc840364f40b6948f9b71bda1cfccd7616e7c50023b8a117a16fc0", "b8abe2b6bf298130521f8522fa97a47896f53cb0e337bffbc536a60ec8dd4c9d") or
        ("1b4caf64e61b0e2f55bc65f80f2d56e019fe701e23df15ca878a071ead2326a1", "9f7d8062ce7cd23ef2f0b5bb30beb0d4cc9d968ba259e36f734786e9433f0121") or
        ("e2be63bb202ffc89c69b27baa98e5b632e9886c8df87d825d5631807166a0ea1", "09c129558441ef36d7f38c349bf3db33a63a9066683431350608ea067c0340a6") or
        ("82e11beb549d282cb8c79fbbb2ce6ceec5c27c969c36f63dc3fbcfe58ccba1da", "1b46450392890b2975da9185297237a9cbfc83b499d64d857c01ce9b5638d56a") or
        ("ddbb218be7d3c75ac02ae927997b416d6c0e73e6c27895da6b4250021e9ad351", "e232ea34e7d268620077559008e33ab8e8339bb33cac5f0e0229cf76fcc69ac6") or
        ("80c3d83c7be57e26e87ad48a388fbc7eed1dcd7e0dbbc7ac703cc22aae95c802", "66777195c8e3f856f75e2f0f950be8e11f5067168c8fbadccf5698098151477e") or
        ("b10eeb7b9838cd13fd791b15ebcdfbcd110ef9021ebfac86b05ee0a7b0713aa3", "6a70535a1f8f3d2e987cb58e4c053748743e1f3a052b87c0cfe0bb6ee5a2f788") or
        ("64e149c437bb699fe0eee8ddb3ec18855816bde4b93df50a97e448b23513409a", "1f50477fe6c1136c499f44247b43bd54942b494701500455474ca3dfec85298d") or
        ("72fa6bfe8c95f51fc0c113931de2bcaee86871c7f9a8e6a3de8227cd81714b6e", "80c241d9ec5e13fd499445b2a59313ff1d3c836cdad3b0e35c0cc20e4fc0c321") or
        ("a2090cb0a732a960332a1341bbb1e28c0ac82467ca08de4e0fbbf5f71645a21a", "66777195c8e3f856f75e2f0f950be8e11f5067168c8fbadccf5698098151477e") or
        ("aa0866053fcd6da037eaf551bd70ec50d35b49625bb8697a031f44c6d81be450", "6a70535a1f8f3d2e987cb58e4c053748743e1f3a052b87c0cfe0bb6ee5a2f788") or
        ("248ac3ea3159a20c5e2b450410690073c823a42555d9247e6044345e3553959e", "dafe9fdf9ce4d60b9b4a4e229bd0dc5f14556459e4b822050f1137542072257e") or
        ("15cafcf227e31b619e7cc479704bd85e9e696211f147577b320a1f6283bb63b6", "e232ea34e7d268620077559008e33ab8e8339bb33cac5f0e0229cf76fcc69ac6") or
        ("81c798a94583e473f9cfb70883ceb0a750d5e5d3bea23d9c73a2f5e65e9c6330", "b5483d92e595db717dfb6d802ecc951faffd39b6985dd3d1dfeff03b75778d15") or
        ("909a42b540dc6ccaa8717234b134b8b611b2436884810757f1da64a8e9d59663", "6a70535a1f8f3d2e987cb58e4c053748743e1f3a052b87c0cfe0bb6ee5a2f788") or
        ("27f7294beca104b1be147558bfd8cba33766ca0a32d21b9bc3a7a9ad141178bb", "dafe9fdf9ce4d60b9b4a4e229bd0dc5f14556459e4b822050f1137542072257e") or
        ("fef569cd26759e99e3e4efa2338b36f9db75db30fc5b872c8806a590597ce5a2", "66777195c8e3f856f75e2f0f950be8e11f5067168c8fbadccf5698098151477e") or
        ("8fbb884cd4aba349ede7bc7fc9e4ccfb7aea7cab0fc37b57340ff43c64a1264d", "6e9bca933893e687b4108731c2fc3474cfde12e93189123c649b574ae0410756") or
        ("7b634feb3117a10cdd1318cb6e9473eea391914da39fd6148491b51fd38d5396", "6a70535a1f8f3d2e987cb58e4c053748743e1f3a052b87c0cfe0bb6ee5a2f788") or
        ("8fe81d907939a4473e0a68d1482504199c6ac489885a959658f91354198a46b3", "6a70535a1f8f3d2e987cb58e4c053748743e1f3a052b87c0cfe0bb6ee5a2f788") or
        ("784fc34997bd69345966b375cb6996cbb011e414c814a5dcc47d124803c482a8", "66777195c8e3f856f75e2f0f950be8e11f5067168c8fbadccf5698098151477e") or
        ("c195071f462a22ff8ce3befab3d7b2474654f2d065355eddade891f8ebae1d4f", "b5483d92e595db717dfb6d802ecc951faffd39b6985dd3d1dfeff03b75778d15") or
        ("ffdb7267b68a3a04dfc24d7c514cf7588baba5b6a9f7bb75962dd3701f6ac0fc", "6e9bca933893e687b4108731c2fc3474cfde12e93189123c649b574ae0410756") or
        ("f75260cfa2b23c5a4caabd3b4f3213c5b96407d6ca4381af5f3774050c023a8f", "10d0a63e9563a1fadc0bd01c30801a3951d6c7e405cb1c3a4bbb171b785aac72") or
        ("e56511cfea9e8d3460e0b62edcf431dde19a6bed3a7434bc33dd6fc38087bcd2", "3efdae1dec18a8965ad74e9a381b5ef49d366347c53a6644095544fe20789033") or
        ("3ae93cc251e56e4dc1874403ae01c771430f23398247b75c43bee50bbdfa69fb", "b8abe2b6bf298130521f8522fa97a47896f53cb0e337bffbc536a60ec8dd4c9d") or
        ("698aacf944959e791ccdfba2faca5db403ef459fe896a58099d2dea6c8175a79", "1f50477fe6c1136c499f44247b43bd54942b494701500455474ca3dfec85298d") or
        ("7800bc1cc3507b82008fec9952cac75106cb95d32f7d883a9d8b6e318404ccad", "1f50477fe6c1136c499f44247b43bd54942b494701500455474ca3dfec85298d") or
        ("537157bfd17f5caa5cf994ca7b3dfedfcad9067c091a0ff20bd73e881b0bec60", "6a70535a1f8f3d2e987cb58e4c053748743e1f3a052b87c0cfe0bb6ee5a2f788") or
        ("7d8baede4aeef5f08f2e3d5e52212e5d47d5a04b50c50ae7706d7e6a0744360a", "3efdae1dec18a8965ad74e9a381b5ef49d366347c53a6644095544fe20789033") or
        ("4a8acab47aba9c8094957b752018c1d135ddb632c2dac22e9f848dcc595f0485", "9f7d8062ce7cd23ef2f0b5bb30beb0d4cc9d968ba259e36f734786e9433f0121") or
        ("5820eda5aaee813d1577fc48287664ee9d1b3dd9500cd62d0a99e40c6cd9476b", "09c129558441ef36d7f38c349bf3db33a63a9066683431350608ea067c0340a6") or
        ("deac0488fea3e989122ae424a2c2e09660ffa5b72abafa1a36a1e2bf763f8800", "80c241d9ec5e13fd499445b2a59313ff1d3c836cdad3b0e35c0cc20e4fc0c321") or
        ("5e2a5a4aeaf526f21e7ee6811ccfb75c881508a79be953556a7e4d67e73f7c78", "dafe9fdf9ce4d60b9b4a4e229bd0dc5f14556459e4b822050f1137542072257e") or
        ("f7f3ac0a022ddc0582ebb8eedcfa83bf9dd355656448b4d591dde0f9e7225be2", "6a70535a1f8f3d2e987cb58e4c053748743e1f3a052b87c0cfe0bb6ee5a2f788") or
        ("d8836d8feef39666a270a0a12601f934a86b1288ccce5068eb585ae68fb0cc95", "b8abe2b6bf298130521f8522fa97a47896f53cb0e337bffbc536a60ec8dd4c9d") or
        ("6599e10826a61ce0b9cd1923a4c2d438df93c770b485d2ccb951b08f519250db", "9f7d8062ce7cd23ef2f0b5bb30beb0d4cc9d968ba259e36f734786e9433f0121") or
        ("44cc0ec258acd7e7ee92e4b43406a311142b25ef6a33b663d89550349998b385", "09c129558441ef36d7f38c349bf3db33a63a9066683431350608ea067c0340a6") or
        ("b7535080389ed46b5e68090af00e6c663bc0e200c15d6bf64f626146e89ce834", "1b46450392890b2975da9185297237a9cbfc83b499d64d857c01ce9b5638d56a") or
        ("c8f55bbf8f10286f8118b841fa7d9cecc76d6ccb8ba647fa39c2ce69f3fa8bb9", "dafe9fdf9ce4d60b9b4a4e229bd0dc5f14556459e4b822050f1137542072257e") or
        ("51508fcbe654f755bad237d66fc3a4e16942e8ff2ede1d271004158e31021ccb", "6a70535a1f8f3d2e987cb58e4c053748743e1f3a052b87c0cfe0bb6ee5a2f788") or
        ("678bf58483e6b930f647c9f693b60257814633243c18adaa4f1825ec1cd93a15", "1f50477fe6c1136c499f44247b43bd54942b494701500455474ca3dfec85298d") or
        ("08ab41dea1cf64592814bd460a52f1f8379fb3fda145690353396008cea3b155", "09c129558441ef36d7f38c349bf3db33a63a9066683431350608ea067c0340a6") or
        ("caa1cdedd220fb3c33b9cbd8a05351ae1682fd703093e50306fb4ed936747cbf", "1b46450392890b2975da9185297237a9cbfc83b499d64d857c01ce9b5638d56a") or
        ("de16c51813d7f38ceb2eff75a389e0a3ec615933d479e14b21f5d46b7fa78da3", "c74a7578417e1c6ea35fe370743ad1439ba07415c9674e33897af09f71a0ac20") or
        ("cde616810819d785b35c7c559a567fd3626a8e0d12ea32203653dbbdce021c95", "892fb39a3f75e46f0e1053760bd8735408e83ca4ee80ae71b6f2b83fc4ff50e0") or
        ("9488ec6f4eb42cfcbe03343d0fda73f39da874668f776bc9134ae2b9cad59d93", "c74a7578417e1c6ea35fe370743ad1439ba07415c9674e33897af09f71a0ac20") or
        ("b5f6b2346260e64c3c7a4b4b5bc19e4277eb4085b84a58021b2832e7f4a10a7a", "892fb39a3f75e46f0e1053760bd8735408e83ca4ee80ae71b6f2b83fc4ff50e0") or
        ("cd7292e390952649835244541eb3fbd6b4283ce4a9158cc24e20c3a677b5fc07", "892fb39a3f75e46f0e1053760bd8735408e83ca4ee80ae71b6f2b83fc4ff50e0") or
        ("efd2b57fa4d8b36ef44fa69c2f331e6c4741d83399830b5d54455247a7fdbe97", "42873723f82dcb25f9016d324c487a30aa1b04e0ffc82aa170230a026be1e64a") or
        ("e81666a28a4cce151913863b2967c9c0d09b3f2747a1e92970ccbe116041f40a", "9c70ebd00c1d2ce4635737ade964c5d85db92f556e5ce6a9b7bed063ce762d90") or
        ("d0c619184651a9a98b1ff5282e06111c24edb801f5a19d88e2a97e13acaeab28", "be98c326244c6f43e61f2949c601afb74733796247323f37bb5543402eba113f") or
        ("e2d6a2f2a0b4d08c923576c1e5a5695f39dacf800445c86fdd24f46457c8c0da", "15ad5a7087b37703e0ad940f86ab68e95e7306c82aa9b2ab2bf9644f34205cdd") or
        ("2b07b52c42b9419ff1b2e78d2298831ada212e713e2d015d5d5f98390a737331", "b00a1965ee047287871e41b4c18308613231ba5c3be1729260ce64eec60b0117") or
        ("a99c1221609e1fda0e1b3948cb3125ef9a4f1f01af4b999ee7922206e159e82f", "892fb39a3f75e46f0e1053760bd8735408e83ca4ee80ae71b6f2b83fc4ff50e0") or
        ("e04fca02000b0a16e9ae1c461e710cec128cabe53ae61eede1f1c2bd86b8efb2", "c74a7578417e1c6ea35fe370743ad1439ba07415c9674e33897af09f71a0ac20") or
        ("30b334b26ea5022d2a54ee165c6add2c2d958010b72935929e9a4847e8cc46a4", "892fb39a3f75e46f0e1053760bd8735408e83ca4ee80ae71b6f2b83fc4ff50e0") or
        ("30069e8447a002f4bfefb8939a103f081d158336528fe5a402f1ecabf0496d6e", "892fb39a3f75e46f0e1053760bd8735408e83ca4ee80ae71b6f2b83fc4ff50e0") or
        ("23b4bcba30015281654fcebf3529dc39f0e8476599e55a5b0775177168b52886", "892fb39a3f75e46f0e1053760bd8735408e83ca4ee80ae71b6f2b83fc4ff50e0") or
        ("9311145dff7c0258e4e0c0c1051e373e8ae7cb83c0868aa92459359a00a496cd", "c74a7578417e1c6ea35fe370743ad1439ba07415c9674e33897af09f71a0ac20");

    static bool IsCapturedLevelSixSeventeenthFrontier(string dataHash, string heapHash) =>
        dataHash == "c077395859534d647a3735e38603e873fab9a070abcb6e5dbfde15640b7dde31" &&
        heapHash == "2734975e806a175275d8376d3e13dcbc19fa5179269bf4f1491fa4b54e9584c8";

    static bool IsCapturedLevelSixEighteenthFrontier(string dataHash, string heapHash) =>
        dataHash == "bcd7fbb2fecf74df598b98d31079dc34efafab0ce6895019c8267e1c0b398640" &&
        heapHash == "e08860aff272cde06ac8460b519a573d2de0a95ffd5a76f2b49f6da789184b61";

    static bool IsCapturedLevelTenSpecies77(byte[] data, byte[] actor) => actor[1] == 77 &&
        Word(actor, 10) == 0x000f && Word(actor, 30) == 0 && actor[26] == 0 &&
        Word(actor, 28) == 0x6534 && actor.AsSpan(34, 8)
            .SequenceEqual(new byte[] { 0x05, 0x12, 0x04, 0x31, 0x05, 0x12, 0x04, 0x01 }) &&
        MovementRules.GetDistance(new(actor[23], actor[22]), new(data[0x4e23], data[0x4e22])) > 1;

    static void SynchronizeGeneratedFloorActorClocks(byte[] data, ItemStore items)
    {
        uint now = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x3d0a));
        foreach (byte[] actor in ReadScheduledActors(data, items))
            BinaryPrimitives.WriteUInt32LittleEndian(actor.AsSpan(14), now);
    }

    static RecoveredEpisodeTwoStartWorld PlaceStairActor(byte[] data, RecoveredEpisodeTwoStartWorld stagedWorld, ItemStore items,
        ushort actorHandle, MapPosition destination)
    {
        int cell = 0x0cf2 + (destination.Y * 64 + destination.X) * 3;
        if (data[cell] == 0x10 || data[cell + 2] != 0)
            throw new NotSupportedException("C2 stair actor arrival on a special or occupied cell is not recovered.");
        bool[] occupied = new bool[256];
        foreach (byte index in stagedWorld.ObjectHandles.Keys) occupied[index] = true;
        byte objectIndex = MapObjectAllocation.FindFreeSlot(occupied);
        if (objectIndex == 0) throw new NotSupportedException("C2 stair actor arrival has no free map-object slot.");
        byte[] actor = items.Record(actorHandle), mapObject = items.AllocateMapObject(out ushort objectHandle);
        ItemStore.Put(mapObject, 0, actorHandle);
        var handles = stagedWorld.ObjectHandles.ToDictionary();
        var objects = stagedWorld.MapObjects.ToDictionary();
        handles.Add(objectIndex, objectHandle);
        objects.Add(objectIndex, mapObject);
        ItemStore.Put(data, 0x4a66 + objectIndex * 2, objectHandle);
        data[cell + 2] = objectIndex;
        actor[21] = 0xff;
        actor[22] = checked((byte)destination.Y);
        actor[23] = checked((byte)destination.X);
        actor[11] |= 4;
        uint delay = (uint)Math.Max(1, actor[7] * 50 / actor[6]);
        BinaryPrimitives.WriteUInt32LittleEndian(actor.AsSpan(14),
            unchecked(BinaryPrimitives.ReadUInt32LittleEndian(actor.AsSpan(14)) + delay));
        items.RegisterEntity(actorHandle);
        return stagedWorld with { ObjectHandles = handles, MapObjects = objects };
    }

    bool RelocateGeneratedActorToEmptyCell(byte[] data, RecoveredEpisodeTwoStartWorld stagedWorld,
        ItemStore items, byte[] actor, MapPosition destination, uint? clock = null)
    {
        int width = stagedWorld.Width, height = stagedWorld.Height;
        var indices = new byte[height * 64];
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
            indices[y * 64 + x] = data[0x0cf4 + (y * 64 + x) * 3];
        var records = new MapObjectRecord?[256];
        foreach (var pair in stagedWorld.MapObjects)
        {
            byte[] raw = pair.Value;
            ushort contents = ItemStore.Word(raw, 2), count = 0;
            if (contents != 0)
            {
                byte[] list = items.Record(contents);
                if (list.Length < 0x26) return false;
                count = ItemStore.Word(list, 0x24);
            }
            if (ItemStore.Word(data, 0x4a66 + pair.Key * 2) != stagedWorld.ObjectHandles[pair.Key]) return false;
            records[pair.Key] = new(ItemStore.Word(raw, 0), contents, raw[4], raw[5],
                ItemStore.Word(raw, 6), count);
        }
        byte[] code = image.Data(image.Segments[15]);
        EntityRelocation relocation = EntityRelocationRules.Commit(
            new MapPosition(actor[23], actor[22]), destination, stagedWorld.Width, stagedWorld.Height,
            ItemStore.Word(actor, 28), actor[21], clock ?? ItemStore.Read32(actor, 14), actor[7], actor[6],
            indices, records, code.AsSpan(0x0aa7, 49));
        if (!relocation.Success || stagedWorld.ObjectHandles is not Dictionary<byte, ushort> handles ||
            stagedWorld.MapObjects is not Dictionary<byte, byte[]> mapObjects) return false;

        var updatedObjects = new Dictionary<byte, byte[]>();
        for (int slot = 1; slot < records.Length; slot++)
        {
            if (records[slot] is not MapObjectRecord value) continue;
            byte index = checked((byte)slot);
            if (!handles.TryGetValue(index, out ushort handle))
            {
                handle = ItemStore.Word(data, 0x4a66);
                if (handle != 0)
                {
                    if (!items.Records.TryGetValue(handle, out byte[]? freeRecord) || freeRecord.Length != 8 ||
                        freeRecord.AsSpan().ContainsAnyExcept((byte)0)) return false;
                    ItemStore.Put(data, 0x4a66, (ushort)0);
                    freeRecord.AsSpan().Clear();
                }
                else handle = items.Allocate(new byte[8]);
                handles.Add(index, handle);
                ItemStore.Put(data, 0x4a66 + index * 2, handle);
            }
            byte[] record = items.Record(handle);
            ItemStore.Put(record, 0, value.EntityReference);
            ItemStore.Put(record, 2, value.ContentsReference);
            record[4] = value.Flags4; record[5] = value.Flags5;
            ItemStore.Put(record, 6, value.Word6);
            updatedObjects.Add(index, record);
        }
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
            data[0x0cf4 + (y * 64 + x) * 3] = indices[y * 64 + x];
        actor[21] = relocation.Direction;
        actor[22] = checked((byte)destination.Y); actor[23] = checked((byte)destination.X);
        ItemStore.Put32(actor, 14, relocation.Clock);
        mapObjects.Clear();
        foreach (var pair in updatedObjects) mapObjects.Add(pair.Key, pair.Value);
        return true;
    }

    internal bool RunGeneratedDefaultActor(byte[] data, RecoveredEpisodeTwoStartWorld stagedWorld, ItemStore items,
        byte[] actor, MapPosition actorTarget, uint now, List<string> messages,
        bool allowCapturedSpecialDescriptor = false, bool allowCapturedSpecies79MixedSentinel = false,
        bool preserveTargetOnNoStep = false)
    {
        // The alt119 level-five scorpion keeps its native mixed target sentinel (y=0xff, x=19) until its next
        // captured actor turn; admit only that exact species/level shape.
        bool levelFiveGiantScorpionMixedSentinel = Word(data, 0x0096) == 5 && actor[1] == 106 &&
            Word(actor, 10) == 0x87 && actor[24] == 0xff && actor[25] < 64;
        if ((ItemStore.Word(actor, 10) & 0x202) != 2 || actor[6] == 0 || actor[21] is > 7 and not 0xff ||
            actor[24] == 0xff != (actor[25] == 0xff) && actor[1] is not (24 or 97) &&
            !(allowCapturedSpecialDescriptor && Word(data, 0x0096) == 20 && actor[1] == 119 ||
              allowCapturedSpecies79MixedSentinel && Word(data, 0x0096) == 20 && actor[1] == 79 ||
              levelFiveGiantScorpionMixedSentinel)) return false;
        if (!allowCapturedSpecialDescriptor && Enumerable.Range(0, actor[18])
            .Any(index => (actor[36 + index * 4] & 1) != 0)) return false;
        byte[] creatureCode = image.Data(image.Segments[15]);
        byte[] creatureDefinitions = creatureCode;
        uint random = ItemStore.Read32(data, 0x4fca);
        ushort Next(ushort bound)
        {
            RandomStep step = EpisodeTwoRandomRules.Next(random, bound);
            random = step.State;
            ItemStore.Put32(data, 0x4fca, random);
            return step.Value;
        }
        bool CanEnter(MapPosition point, ushort mode)
        {
            int cell = 0x0cf2 + (point.Y * 64 + point.X) * 3;
            byte index = data[cell + 2];
            ushort? first = null;
            if (index != 0)
            {
                if (!stagedWorld.MapObjects.TryGetValue(index, out byte[]? record)) return false;
                first = ItemStore.Word(record, 0);
            }
            return EpisodeTwoCreatureMovementRules.CanEnter(creatureDefinitions, terrainDefinitions,
                Word(data, 0x038a), Word(data, 0x0388), actorTarget, point.X, point.Y,
                data[cell], data[0x0cf2 + (actor[22] * 64 + actor[23]) * 3], mode, actor[1], first);
        }
        void Delay()
        {
            uint amount = (uint)Math.Max(1, actor[7] * 50 / actor[6]);
            BinaryPrimitives.WriteUInt32LittleEndian(actor.AsSpan(14), unchecked(
                BinaryPrimitives.ReadUInt32LittleEndian(actor.AsSpan(14)) + amount));
        }
        bool Relocate(MapPosition destination)
        {
            int oldCell = 0x0cf2 + (actor[22] * 64 + actor[23]) * 3;
            int newCell = 0x0cf2 + (destination.Y * 64 + destination.X) * 3;
            if (data[newCell] == 0x10)
            {
                var player = new MapPosition(data[0x4e23], data[0x4e22]);
                bool visible = VisibilityRules.HasLineOfSight(player, destination, point =>
                    (terrainDefinitions[0xf6 + data[0x0cf2 + (point.Y * 64 + point.X) * 3] * 4] & 0x40) == 0);
                EntityDoorChange change = EntityMovementRules.ChangeClosedDoor(data[newCell + 1], data[newCell + 2],
                    Word(creatureCode, 0x00c9 + actor[1] * 0x12), BinaryPrimitives.ReadUInt32LittleEndian(actor.AsSpan(14)),
                    actor[7], actor[6], visible);
                data[newCell] = change.Terrain;
                data[newCell + 1] = change.Flags;
                data[newCell + 2] = change.ObjectIndex;
                BinaryPrimitives.WriteUInt32LittleEndian(actor.AsSpan(14), change.Clock);
                if (change.Message is ushort text)
                    messages.Add(OriginalTextRecovery.Read(image, text));
                return true;
            }
            byte sourceIndex = data[oldCell + 2], destinationIndex = data[newCell + 2];
            if (sourceIndex == 0 || !stagedWorld.ObjectHandles.TryGetValue(sourceIndex, out ushort sourceHandle) ||
                !stagedWorld.MapObjects.TryGetValue(sourceIndex, out byte[]? sourceObject) ||
                sourceHandle != ItemStore.Word(data, 0x4a66 + sourceIndex * 2) ||
                ItemStore.Word(sourceObject, 0) != ItemStore.Word(actor, 28)) return false;
            if (destinationIndex == 0) return RelocateGeneratedActorToEmptyCell(data, stagedWorld, items, actor, destination);
            if (!stagedWorld.MapObjects.TryGetValue(destinationIndex, out byte[]? destinationObject) ||
                ItemStore.Word(destinationObject, 0) != 0) return false;
            ushort contents = ItemStore.Word(sourceObject, 2), count = 0;
            if (contents != 0)
            {
                byte[] list = items.Record(contents);
                if (list.Length < 0x26) return false;
                count = ItemStore.Word(list, 0x24);
            }
            bool discardSource = new MapObjectRecord(0, contents, sourceObject[4], sourceObject[5],
                ItemStore.Word(sourceObject, 6), count).IsDiscardable;
            if (discardSource)
            {
                if (stagedWorld.ObjectHandles is not Dictionary<byte, ushort> handles ||
                    stagedWorld.MapObjects is not Dictionary<byte, byte[]> mapObjects ||
                    !handles.Remove(sourceIndex) || !mapObjects.Remove(sourceIndex)) return false;
                if (contents != 0) items.FreeInventory(contents);
                items.Record(sourceHandle).AsSpan().Clear();
                ItemStore.Put(data, 0x4a66 + sourceIndex * 2, (ushort)0);
                if (ItemStore.Word(data, 0x4a66) == 0) ItemStore.Put(data, 0x4a66, sourceHandle);
                else items.Free(sourceHandle);
                data[oldCell + 2] = 0;
            }
            else
            {
                ItemStore.Put(sourceObject, 0, (ushort)0);
                sourceObject.CopyTo(items.Record(sourceHandle), 0);
            }
            ItemStore.Put(destinationObject, 0, ItemStore.Word(actor, 28));
            destinationObject.CopyTo(items.Record(stagedWorld.ObjectHandles[destinationIndex]), 0);
            actor[21] = creatureCode[0x0aa7 + (destination.Y - actor[22] + 3) * 7 + destination.X - actor[23] + 3];
            actor[22] = checked((byte)destination.Y); actor[23] = checked((byte)destination.X);
            Delay();
            return true;
        }

        uint due = BinaryPrimitives.ReadUInt32LittleEndian(actor.AsSpan(14));
        var handlerOrigin = new MapPosition(actor[23], actor[22]);
        int handlerOriginCell = 0x0cf2 + (handlerOrigin.Y * 64 + handlerOrigin.X) * 3;
        bool handlerOriginRequestsRandomMove = (data[handlerOriginCell + 1] & 0x20) != 0;
        var handlerPlayer = new MapPosition(data[0x4e23], data[0x4e22]);
        int handlerDistance = MovementRules.GetDistance(handlerOrigin, handlerPlayer);
        byte handlerRange = creatureCode[0x00bd + actor[1] * 0x12 + 4];
        bool handlerLineOfSight = VisibilityRules.HasLineOfSight(handlerOrigin, handlerPlayer, point =>
            (terrainDefinitions[0xf6 + data[0x0cf2 + (point.Y * 64 + point.X) * 3] * 4] & 0x40) == 0);
        int handlerPlayerCell = 0x0cf2 + (handlerPlayer.Y * 64 + handlerPlayer.X) * 3;
        bool seesPlayerAtHandlerEntry = handlerLineOfSight &&
            (handlerDistance < handlerRange || (data[handlerPlayerCell + 1] & 4) != 0);
        if (actor[1] == 96 && due < now && MovementRules.GetDistance(
                new(actor[23], actor[22]), actorTarget) == 1)
        {
            RandomStep attackGate = EpisodeTwoRandomRules.Next(ItemStore.Read32(data, 0x4fca), 2);
            if (attackGate.Value != 0)
            {
                uint fleeRandom = attackGate.State;
                for (int attempt = 0; attempt < 3; attempt++)
                {
                    RandomStep direction = EpisodeTwoRandomRules.Next(fleeRandom, 8);
                    fleeRandom = direction.State;
                    short[] delta = GeneratedDirection(direction.Value);
                    var point = new MapPosition((short)(actor[23] + delta[0]), (short)(actor[22] + delta[1]));
                    if (CanEnter(point, 3))
                    {
                        if (!Relocate(point))
                            throw new NotSupportedException($"C2 species96 flee relocation at 1078:3abe is unrecovered for ({point.X},{point.Y}).");
                        ItemStore.Put32(data, 0x4fca, fleeRandom);
                        return BinaryPrimitives.ReadUInt32LittleEndian(actor.AsSpan(14)) > now;
                    }
                }
                ItemStore.Put32(data, 0x4fca, fleeRandom);
                Delay();
                return BinaryPrimitives.ReadUInt32LittleEndian(actor.AsSpan(14)) > now;
            }
            ItemStore.Put32(data, 0x4fca, attackGate.State);
        }
        while (due < now)
        {
            actor[26] = 0;
            MapPosition? storedTarget = null;
            MapPosition? destination;
            if (actor[1] is 0 or 96)
            {
                var origin = new MapPosition(actor[23], actor[22]);
                var player = new MapPosition(data[0x4e23], data[0x4e22]);
                bool visible = MovementRules.GetDistance(origin, player) == 1 &&
                    VisibilityRules.HasLineOfSight(origin, player, point =>
                        (terrainDefinitions[0xf6 + data[0x0cf2 + (point.Y * 64 + point.X) * 3] * 4] & 0x40) == 0);
                if (visible)
                {
                    actor[24] = data[0x4e22];
                    actor[25] = data[0x4e23];
                    EpisodeTwoCreatureAttackActions.Run(data, actor, image, messages, items);
                    due = BinaryPrimitives.ReadUInt32LittleEndian(actor.AsSpan(14));
                    if (actor[1] == 0 && due <= now) continue;
                    return due > now;
                }
            }
            if (actor[1] == 97)
            {
                byte range = creatureCode[0x00bd + actor[1] * 0x12 + 4];
                var origin = new MapPosition(actor[23], actor[22]);
                var player = new MapPosition(data[0x4e23], data[0x4e22]);
                int distance = MovementRules.GetDistance(origin, player);
                if (distance <= 1)
                {
                    bool canSeePlayer = VisibilityRules.HasLineOfSight(origin, player, point =>
                        (terrainDefinitions[0xf6 + data[0x0cf2 + (point.Y * 64 + point.X) * 3] * 4] & 0x40) == 0);
                    if (distance != 1 || !canSeePlayer) return false;
                    actor[24] = data[0x4e22];
                    actor[25] = data[0x4e23];
                    EpisodeTwoManticoreAttacks.Run(data, actor, image, messages);
                    due = BinaryPrimitives.ReadUInt32LittleEndian(actor.AsSpan(14));
                    return due > now;
                }
                bool visible = VisibilityRules.HasLineOfSight(origin, player, point =>
                    (terrainDefinitions[0xf6 + data[0x0cf2 + (point.Y * 64 + point.X) * 3] * 4] & 0x40) == 0);
                int playerCell = 0x0cf2 + (player.Y * 64 + player.X) * 3;
                bool targetAvailable = distance < range || (data[playerCell + 1] & 4) != 0;
                if (distance <= 1)
                {
                    if (!visible) return false;
                    actor[24] = data[0x4e22];
                    actor[25] = data[0x4e23];
                    EpisodeTwoManticoreAttacks.Run(data, actor, image, messages);
                    return true;
                }
                if (visible && targetAvailable)
                {
                    actor[24] = data[0x4e22];
                    actor[25] = data[0x4e23];
                    destination = EpisodeTwoCreatureMovementRules.ChoosePursuitStep(origin, player,
                        point => CanEnter(point, 0));
                }
                else if (actor[24] != 0xff && actor[25] < 64)
                {
                    var remembered = new MapPosition(actor[25], actor[24]);
                    storedTarget = remembered;
                    destination = EpisodeTwoCreatureMovementRules.ChoosePursuitStep(origin, remembered,
                        point => CanEnter(point, 1));
                    if (destination is null)
                    {
                        actor[24] = 0xff;
                        storedTarget = null;
                    }
                }
                else if (actor[21] == 0xff || handlerOriginRequestsRandomMove)
                {
                    destination = null;
                    for (int attempt = 0; attempt < 3; attempt++)
                    {
                        short[] delta = GeneratedDirection(Next(8));
                        var point = new MapPosition((short)(actor[23] + delta[0]), (short)(actor[22] + delta[1]));
                        if (!CanEnter(point, 3)) continue;
                        destination = point;
                        break;
                    }
                }
                else
                {
                    destination = GeneratedWanderStep(actor, CanEnter);
                    if (destination is null) actor[21] = 0xff;
                }
            }
            else if (actor[1] is >= 35 and <= 58)
            {
                var origin = new MapPosition(actor[23], actor[22]);
                int distance = MovementRules.GetDistance(origin, actorTarget);
                byte range = creatureCode[0x00bd + actor[1] * 0x12 + 4];
                int targetCell = 0x0cf2 + (actorTarget.Y * 64 + actorTarget.X) * 3;
                bool visible = (distance < range || (data[targetCell + 1] & 4) != 0) &&
                    VisibilityRules.HasLineOfSight(origin, actorTarget, point =>
                        (terrainDefinitions[0xf6 + data[0x0cf2 + (point.Y * 64 + point.X) * 3] * 4] & 0x40) == 0);
                bool viewport = origin.X >= BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x3d84)) &&
                    origin.X <= BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x4dde)) &&
                    origin.Y >= BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x4be8)) &&
                    origin.Y <= BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x3cf6));
                ushort counter = BinaryPrimitives.ReadUInt16LittleEndian(actor.AsSpan(32));
                if (visible && (viewport || (actor[10] & 0x80) != 0))
                {
                    if (counter >= 4) BinaryPrimitives.WriteUInt16LittleEndian(actor.AsSpan(32), (ushort)(counter - 1));
                    else if (counter != 0 && Next(4) == 0)
                    {
                        ushort specialType = BinaryPrimitives.ReadUInt16LittleEndian(actor.AsSpan(30));
                        if (specialType != 27) return false;
                        messages.Add(EpisodeTwoCreatureAttackTextRecovery.ReadBreath(image, actor[1], (byte)(specialType << 1)));
                        data[0x023e] = 0;
                        TimedDamageQueue.Insert(data, items, 0x40e,
                            new TimedEffect(BinaryPrimitives.ReadUInt16LittleEndian(actor.AsSpan(2)), TimedDamageQueue.Damage32, 1, 0, 0));
                        actor[21] = creatureCode[0x00aa7 + (data[0x4e22] - actor[22] + 3) * 7 + data[0x4e23] - actor[23] + 3];
                        Delay();
                        BinaryPrimitives.WriteUInt16LittleEndian(actor.AsSpan(32), (ushort)(counter - 1));
                        data[0x4e2e] = unchecked((byte)(data[0x4e2e] - 10));
                        return true;
                    }
                }
                if (visible && distance == 1)
                {
                    actor[24] = data[0x4e22];
                    actor[25] = data[0x4e23];
                    EpisodeTwoCreatureAttackActions.Run(data, actor, image, messages, items);
                    due = BinaryPrimitives.ReadUInt32LittleEndian(actor.AsSpan(14));
                    if (due > now) return true;
                    continue;
                }
                if (visible)
                {
                    actor[24] = data[0x4e22];
                    actor[25] = data[0x4e23];
                    destination = EpisodeTwoCreatureMovementRules.ChoosePursuitStep(origin, actorTarget,
                        point => CanEnter(point, 0));
                }
                else if (actor[21] == 0xff || handlerOriginRequestsRandomMove)
                {
                    destination = null;
                    for (int attempt = 0; attempt < 3; attempt++)
                    {
                        short[] delta = GeneratedDirection(Next(8));
                        var point = new MapPosition((short)(actor[23] + delta[0]), (short)(actor[22] + delta[1]));
                        if (!CanEnter(point, 3)) continue;
                        destination = point;
                        break;
                    }
                }
                else
                {
                    destination = GeneratedWanderStep(actor, CanEnter);
                    if (destination is null) actor[21] = 0xff;
                }
            }
            else
            {
                var origin = new MapPosition(actor[23], actor[22]);
                var player = new MapPosition(data[0x4e23], data[0x4e22]);
                int distance = MovementRules.GetDistance(origin, player);
                byte range = creatureCode[0x00bd + actor[1] * 0x12 + 4];
                int playerCell = 0x0cf2 + (player.Y * 64 + player.X) * 3;
                bool visible = seesPlayerAtHandlerEntry;
                bool overlappingCapturedHornedDevil = allowCapturedSpecialDescriptor && Word(data, 0x0096) == 20 &&
                    actor[1] == 119 && distance == 0;
                if ((visible && distance == 1) || overlappingCapturedHornedDevil)
                {
                    if (distance == 1 && (actor[11] & 4) != 0)
                    {
                        actor[24] = data[0x4e22];
                        actor[25] = data[0x4e23];
                        actor[11] &= 0xfb;
                        Delay();
                        due = BinaryPrimitives.ReadUInt32LittleEndian(actor.AsSpan(14));
                        if (due > now) return true;
                        continue;
                    }
                    actor[24] = data[0x4e22];
                    actor[25] = data[0x4e23];
                    EpisodeTwoCreatureAttackActions.Run(data, actor, image, messages, items);
                    due = BinaryPrimitives.ReadUInt32LittleEndian(actor.AsSpan(14));
                    if (due > now) return true;
                    continue;
                }
                if (visible)
                {
                    actor[24] = data[0x4e22];
                    actor[25] = data[0x4e23];
                    destination = EpisodeTwoCreatureMovementRules.ChoosePursuitStep(origin, player,
                        point => CanEnter(point, 0));
                    if (destination is null && !preserveTargetOnNoStep) actor[24] = 0xff;
                }
                else if (actor[24] != 0xff && actor[25] < 64)
                {
                    var remembered = new MapPosition(actor[25], actor[24]);
                    storedTarget = remembered;
                    destination = EpisodeTwoCreatureMovementRules.ChoosePursuitStep(origin, remembered,
                        point => CanEnter(point, 1));
                    if (destination is null) actor[24] = 0xff;
                }
                else if (actor[21] == 0xff || handlerOriginRequestsRandomMove)
                {
                    destination = null;
                    for (int attempt = 0; attempt < 3; attempt++)
                    {
                        short[] delta = GeneratedDirection(Next(8));
                        var point = new MapPosition((short)(actor[23] + delta[0]), (short)(actor[22] + delta[1]));
                        if (!CanEnter(point, 3)) continue;
                        destination = point;
                        break;
                    }
                }
                else
                {
                    destination = GeneratedWanderStep(actor, CanEnter);
                    if (destination is null) actor[21] = 0xff;
                }
            }

            if (destination is { } move && !Relocate(move)) return false;
            if (destination is { } moved && storedTarget == moved) actor[24] = 0xff;
            if (destination is null) Delay();
            due = BinaryPrimitives.ReadUInt32LittleEndian(actor.AsSpan(14));
        }
        return due >= now;
    }

    static MapPosition? GeneratedWanderStep(byte[] actor, Func<MapPosition, ushort, bool> canEnter)
    {
        for (int turn = 0; turn <= 4; turn++)
        {
            int[] offsets = turn == 0 ? [0] : turn < 4 ? [turn, -turn] : [-4];
            foreach (int offset in offsets)
            {
                int direction = (actor[21] + offset + 8) % 8;
                short[] delta = GeneratedDirection((ushort)direction);
                var point = new MapPosition((short)(actor[23] + delta[0]), (short)(actor[22] + delta[1]));
                if (canEnter(point, 2)) return point;
            }
        }
        return null;
    }

    static short[] GeneratedDirection(ushort direction) => direction switch
    {
        0 => [0, -1], 1 => [1, -1], 2 => [1, 0], 3 => [1, 1],
        4 => [0, 1], 5 => [-1, 1], 6 => [-1, 0], 7 => [-1, -1],
        _ => throw new ArgumentOutOfRangeException(nameof(direction))
    };

    public EpisodeTwoPickupResult Pickup()
    {
        lock (gate)
        {
            RequireNoPendingLevelUpChoice();
            byte[] data = world.Player.Data;
            RequireNoGlobParalysisAction(data);
            if (data[0x4FCE] == 4) throw new NotSupportedException("A dead Episode Two character cannot get floor items.");
            if (storyPage != 0) throw new NotSupportedException("Continue the story before getting floor items.");
            if (pendingClairvoyanceTarget || pendingLightTarget || pendingMagicArrowTarget) throw new NotSupportedException("Choose a map tile for the pending target first.");
            _ = ReadState();
            var items = new ItemStore(world, image);
            var result = EpisodeTwoFloorPickupActions.Run(world, items, image);
            var objectHandles = result.World.ObjectHandles.Values.ToHashSet();
            var playerItems = items.Records.Where(pair => !objectHandles.Contains(pair.Key))
                .ToDictionary(pair => pair.Key, pair => pair.Value);
            world = result.World with { Player = result.World.Player with { Items = playerItems } };
            return new(ReadState(), result.Messages);
        }
    }

    public EpisodeTwoPickupResult TakeFloorItemToFreeHand()
    {
        lock (gate)
        {
            RequireNoPendingLevelUpChoice();
            byte[] data = world.Player.Data;
            RequireNoGlobParalysisAction(data);
            if (data[0x4FCE] == 4) throw new NotSupportedException("A dead Episode Two character cannot get floor items.");
            if (storyPage != 0) throw new NotSupportedException("Continue the story before getting floor items.");
            if (pendingClairvoyanceTarget || pendingLightTarget || pendingMagicArrowTarget) throw new NotSupportedException("Choose a map tile for the pending target first.");
            var staged = CloneWorld(world);
            var items = new ItemStore(staged, image);
            var result = EpisodeTwoFloorPickupActions.TakeToFreeHand(staged, items, image);
            var objectHandles = result.World.ObjectHandles.Values.ToHashSet();
            var playerItems = items.Records.Where(pair => !objectHandles.Contains(pair.Key))
                .ToDictionary(pair => pair.Key, pair => pair.Value);
            world = result.World with { Player = result.World.Player with { Items = playerItems } };
            return new(ReadState(), result.Messages);
        }
    }

    public EpisodeTwoItemUseResult Equip(ushort handle, ushort? targetSlot = null)
    {
        lock (gate)
        {
            RequireNoPendingLevelUpChoice();
            byte[] currentData = world.Player.Data;
            var currentItems = new ItemStore(world, image);
            RequireEquipmentAction(currentData, currentItems);
            ushort bag = currentItems.PlayerSlot(13);
            if (bag == 0 || !currentItems.Contents(bag).Contains(handle))
                throw new ArgumentException("Select equipment currently in your Episode Two bag.", nameof(handle));
            byte[] item = currentItems.Record(handle);
            ushort slot = targetSlot ?? EquipmentSlot(item[0]);
            if (!GearSlots.Any(entry => entry.Slot == slot)) throw new ArgumentOutOfRangeException(nameof(targetSlot));
            if (!EquipmentSlots(item[0]).Contains(slot))
                throw new ArgumentException("That Episode Two equipment kind cannot use the selected slot.", nameof(targetSlot));
            if (currentItems.PlayerSlot(slot) != 0)
                throw new ArgumentException("Remove the equipped item from that slot first.");
            if (!CanApplyEquipmentEffects(currentData, slot, item, true, currentItems))
                throw new NotSupportedException("This item's Episode Two activation effects are not recovered.");

            RecoveredEpisodeTwoStartWorld stagedWorld = CloneWorld(world);
            var items = new ItemStore(stagedWorld, image);
            byte[] data = stagedWorld.Player.Data;
            bag = items.PlayerSlot(13);
            items.Remove(bag, handle);
            if (!items.InsertPlayer(slot, handle))
            {
                if (!items.Append(bag, handle, false)) throw new InvalidDataException("Equipment could not be restored to the Episode Two bag.");
                return new(ReadState(), ["That equipment cannot be placed in the slot."]);
            }
            byte actionPhase = data[0x4FCE];
            data[0x4FCE] = 1;
            string[] effectMessages = EpisodeTwoEquipmentEffectRules.ApplyItemEffects(data, slot,
                items.Record(handle), true, effect => PlayerExpiryQueue.InsertEpisodeTwoEffect(data, items, effect), items.Record(items.PlayerHandle));
            data[0x4FCE] = actionPhase;
            bool playMonsterSenseRing = data[0x00B6] != 0 &&
                EpisodeTwoEquipmentEffectRules.HasMonsterSenseActivation(slot, items.Record(handle));
            string[] actorMessages = AdvanceEquipmentTime(data, stagedWorld, items, 100);
            world = CommitItemStore(stagedWorld, items);
            EpisodeTwoSessionSnapshot state = ReadState();
            EpisodeTwoRingAnimationView? animation = playMonsterSenseRing
                ? new(unchecked((short)(state.X * 32 + 16)), unchecked((short)(state.Y * 32 + 16)),
                    Enumerable.Range(0, 12).Select(ObjectDetectionRules.AnimationRadii).ToArray(), 14)
                : null;
            return new(state, [.. effectMessages, "Equipped.", .. actorMessages], animation);
        }
    }

    public EpisodeTwoItemUseResult Unequip(ushort slot)
    {
        lock (gate)
        {
            RequireNoPendingLevelUpChoice();
            byte[] currentData = world.Player.Data;
            var currentItems = new ItemStore(world, image);
            RequireEquipmentAction(currentData, currentItems);
            if (!GearSlots.Any(entry => entry.Slot == slot)) throw new ArgumentOutOfRangeException(nameof(slot));
            ushort handle = currentItems.PlayerSlot(slot);
            if (handle == 0) throw new ArgumentException("That equipment slot is empty.");
            byte[] item = currentItems.Record(handle);
            if ((item[9] & 6) == 4)
                throw new NotSupportedException("Removing cursed Episode Two equipment requires the original confirmation prompt.");
            if (!CanApplyEquipmentEffects(currentData, slot, item, false, currentItems))
                throw new NotSupportedException("This item's Episode Two removal effects are not recovered.");

            RecoveredEpisodeTwoStartWorld stagedWorld = CloneWorld(world);
            var items = new ItemStore(stagedWorld, image);
            byte[] data = stagedWorld.Player.Data;
            ushort bag = items.PlayerSlot(13);
            items.Remove(items.PlayerHandle, handle);
            if (!items.Append(bag, handle))
            {
                if (!items.InsertPlayer(slot, handle, recalculatePlayerLoad: false)) throw new InvalidDataException("Equipment could not be restored to its Episode Two slot.");
                return new(ReadState(), ["Your Episode Two bag cannot hold that equipment."]);
            }
            string[] effectMessages = EpisodeTwoEquipmentEffectRules.ApplyItemEffects(data, slot,
                items.Record(handle), false, effect => PlayerExpiryQueue.InsertEpisodeTwoEffect(data, items, effect), items.Record(items.PlayerHandle));
            string[] actorMessages = AdvanceEquipmentTime(data, stagedWorld, items, 50);
            world = CommitItemStore(stagedWorld, items);
            return new(ReadState(), [.. effectMessages, "Moved to your bag.", .. actorMessages]);
        }
    }

    static ushort EquipmentSlot(byte kind) => kind switch
    {
        7 => 0, 10 => 1, 6 => 2, 5 => 10, 8 => 5, 11 => 6, 9 => 12, 12 => 11, 14 => 9, 15 => 4,
        13 => throw new NotSupportedException("Choose one of the two Episode Two ring slots."),
        _ => throw new NotSupportedException("This Episode Two equipment kind is not recovered.")
    };

    static ushort[] EquipmentSlots(byte kind) => kind == 13 ? [3, 8] : [EquipmentSlot(kind)];

    bool CanApplyEquipmentEffects(ReadOnlySpan<byte> data, ushort slot, ReadOnlySpan<byte> item, bool activate, ItemStore items)
    {
        try
        {
            byte[] candidateData = data.ToArray(), candidateItem = item.ToArray(), candidatePlayer = items.Record(items.PlayerHandle).ToArray();
            EpisodeTwoEquipmentEffectRules.ApplyItemEffects(candidateData, slot, candidateItem, activate,
                PlayerExpiryQueue.RequireSupportedEpisodeTwoEffect, candidatePlayer);
            return true;
        }
        catch (NotSupportedException) { return false; }
        catch (ArgumentException) { return false; }
    }

    void RequireEquipmentAction(byte[] data, ItemStore items)
    {
        RequireNoGlobParalysisAction(data);
        if (storyPage != 0) throw new NotSupportedException("Continue the story before changing equipment.");
        if (pendingClairvoyanceTarget || pendingClairvoyanceSpellTarget || pendingLightTarget || pendingMagicArrowTarget)
            throw new NotSupportedException("Choose or cancel the pending target before changing equipment.");
        if (Word(data, 0x0096) is < 2 or > 5 || data[0x4FCE] != 0)
            throw new NotSupportedException("Episode Two equipment actions are recovered only on level two or generated dungeon levels three through five.");
        PlayerExpiryQueue.RequireSupportedEpisodeTwo(data, items);
        if (Word(data, 0x425A) != 0 || Word(data, 0x4EE6) != 0 ||
            Word(data, 0x40E) != 0 || Word(data, 0x3D98 + 2 * 0x24) != 0)
            throw new NotSupportedException("Episode Two equipment time is not recovered with active player or level effects.");
    }

    string[] AdvanceEquipmentTime(byte[] data, RecoveredEpisodeTwoStartWorld stagedWorld, ItemStore items, ushort baseTime)
    {
        ushort elapsed = ActionCostRules.ScaleRatio(baseTime, Word(data, 0x4E1C), Word(data, 0x4E1A));
        List<string> messages = [];
        bool generatedDungeon = Word(data, 0x0096) is >= 3 and <= 5;
        void AdvanceActors()
        {
            if (!generatedDungeon)
            {
                if (!EpisodeTwoLevelTwoRecovery.TryRunClockOnlyDefaultActors(image, data, ReadScheduledActors(data, items)))
                    throw new NotSupportedException("Episode Two equipment time reached an unrecovered scheduled creature turn.");
            }
            else if (!RunGeneratedFloorActors(data, stagedWorld, items, ReadScheduledActors(data, items),
                         new(data[0x4E23], data[0x4E22]), messages, out _))
                throw new NotSupportedException("Episode Two equipment time reached an unrecovered generated-floor creature turn.");
        }
        bool actorsAdvanced = false;
        Action<ushort>? advanceExpiry = Word(data, 0x4DEC) == 0 ? null : days =>
        {
            AdvanceActors();
            actorsAdvanced = true;
            if (data[0x4FCE] == 4)
                throw new NotSupportedException("C2 equipment expiry after a lethal actor turn is not recovered.");
            if (Word(data, 0x040C) != 0 || Word(data, 0x040E) != 0 || Word(data, 0x425A) != 0 ||
                Word(data, 0x4EE6) != 0 || Word(data, 0x023A) != 0)
                throw new NotSupportedException("C2 equipment expiry after an actor creates another timed or queued action is not recovered.");
            messages.AddRange(PlayerExpiryQueue.AdvanceEpisodeTwo(data, items, days, Carries(items, 9, 8)));
        };
        AdvanceCalendar(data, elapsed, messages.Add, allowKnownDayEffectTick: true, advancePlayerExpiry: advanceExpiry);
        if (!actorsAdvanced) AdvanceActors();
        return messages.ToArray();
    }

    static RecoveredEpisodeTwoStartWorld CommitItemStore(RecoveredEpisodeTwoStartWorld stagedWorld, ItemStore items)
    {
        HashSet<ushort> objectHandles = stagedWorld.ObjectHandles.Values.ToHashSet();
        return stagedWorld with
        {
            Player = stagedWorld.Player with
            {
                Items = items.Records.Where(pair => !objectHandles.Contains(pair.Key))
                    .ToDictionary(pair => pair.Key, pair => pair.Value)
            }
        };
    }

    public EpisodeTwoItemUseResult Use(ushort handle)
    {
        lock (gate)
        {
            RequireNoPendingLevelUpChoice();
            RequireNoGlobParalysisAction(world.Player.Data);
            if (world.Player.Data[0x4FCE] == 4) throw new NotSupportedException("A dead Episode Two character cannot use items.");
            if (storyPage != 0) throw new NotSupportedException("Continue the story before using items.");
            if (pendingClairvoyanceTarget || pendingLightTarget || pendingMagicArrowTarget) throw new NotSupportedException("Choose a map tile for the pending target first.");

            ItemStore source = new(world, image);
            ushort bag = source.PlayerSlot(13);
            if (bag == 0 || !source.Contents(bag).Contains(handle))
                throw new ArgumentException("The requested item is not in the active Episode Two bag.", nameof(handle));
            bool detectMonsters = EpisodeTwoItemUseRules.IsDetectMonstersPotion(source.Record(handle));
            bool detectMonstersScroll = EpisodeTwoItemUseRules.IsDetectMonstersScroll(source.Record(handle));
            bool detectObjects = EpisodeTwoItemUseRules.IsDetectObjectsPotion(source.Record(handle));
            bool detectObjectsScroll = EpisodeTwoItemUseRules.IsDetectObjectsScroll(source.Record(handle));
            bool detectTrapsScroll = EpisodeTwoItemUseRules.IsDetectTrapsScroll(source.Record(handle));
            bool detectTrapsPotion = EpisodeTwoItemUseRules.IsDetectTrapsPotion(source.Record(handle));
            bool mapQuadrant = EpisodeTwoItemUseRules.IsMapQuadrantScroll(source.Record(handle));
            bool mapLevel = EpisodeTwoItemUseRules.IsMapLevelScroll(source.Record(handle));
            bool spellLearningBook = EpisodeTwoItemUseRules.IsSpellLearningBook(source.Record(handle));
            bool levitationPotion = EpisodeTwoItemUseRules.IsLevitationPotion(source.Record(handle));
            bool levitationScroll = EpisodeTwoItemUseRules.IsLevitationScroll(source.Record(handle));
            bool type102Potion = EpisodeTwoItemUseRules.IsType102Potion(source.Record(handle));
            bool trueSightPotion = EpisodeTwoItemUseRules.IsTrueSightPotion(source.Record(handle));
            bool invisibilityPotion = EpisodeTwoItemUseRules.IsInvisibilityPotion(source.Record(handle));
            bool resistancePotion = EpisodeTwoItemUseRules.TryReadResistancePotion(source.Record(handle), out int resistancePotionIndex);
            bool phaseDoor = EpisodeTwoItemUseRules.IsPhaseDoorScroll(source.Record(handle));
            bool teleportScroll = EpisodeTwoItemUseRules.IsTeleportScroll(source.Record(handle));
            bool distillationOfWater = EpisodeTwoItemUseRules.IsDistillationOfWater(source.Record(handle));
            int restoreAttribute = EpisodeTwoItemUseRules.TryReadRestoreAttributePotion(source.Record(handle), out int attribute) ? attribute : -1;
            bool restoreAttributePotion = restoreAttribute >= 0;
            bool attributeChangePotion = EpisodeTwoItemUseRules.TryReadAttributeChangePotion(source.Record(handle), out int changedAttribute, out bool increaseAttribute);
            bool healingItem = HealingItemRules.TryRead(source.Record(handle), out _, out _);
            bool restoreMana = ManaRestorationItemRules.TryRead(source.Record(handle), out _, out _);
            bool neutralizePoison = EpisodeTwoItemUseRules.IsNeutralizePoisonPotion(source.Record(handle)) ||
                EpisodeTwoItemUseRules.IsNeutralizePoisonScroll(source.Record(handle));
            if (!EpisodeTwoItemUseRules.IsSupported(source.Record(handle)))
                throw new NotSupportedException("C2 item use is not recovered for this item.");
            ushort level = Word(world.Player.Data, 0x0096);
            bool generatedTeleportTarget = teleportScroll && level is >= 3 and <= 5 &&
                world.Width == 24 + level * 8 && world.Height == world.Width;
            bool generatedFloorShape = level is >= 3 and <= 5 && world.Width == 24 + level * 8 && world.Height == world.Width;
            bool generatedFloorEmptyActorList = Word(world.Player.Data, 0x4FD2) == 0;
            bool generatedFloorWater = distillationOfWater && generatedFloorShape && generatedFloorEmptyActorList;
            short currentMana = SignedWord(world.Player.Data, 0x4E06);
            short maxManaForItemUse = SignedWord(world.Player.Data, 0x4E08);
            byte manaSubtype = source.Record(handle)[1];
            bool capturedManaState = (currentMana, maxManaForItemUse, manaSubtype) is
                (0, 5, 12 or 17 or 28) or (15, 50, 12 or 28) or (30, 50, 17) or (45, 50, 12);
            bool generatedFloorMana = restoreMana && generatedFloorShape && generatedFloorEmptyActorList && capturedManaState;
            bool generatedFloorPoison = neutralizePoison && generatedFloorShape && generatedFloorEmptyActorList &&
                Word(world.Player.Data, 0x40C) == 0 && Word(world.Player.Data, 0x40E) == 0;
            bool generatedFloorAttributeChange = attributeChangePotion && generatedFloorShape && generatedFloorEmptyActorList;
            bool generatedFloorRestoreAttribute = restoreAttributePotion && generatedFloorShape && generatedFloorEmptyActorList;
            bool generatedFloorMapScroll = (mapQuadrant || mapLevel) && generatedFloorShape && generatedFloorEmptyActorList;
            bool generatedFloorObjectDetection = (detectObjects || detectObjectsScroll) && generatedFloorShape && generatedFloorEmptyActorList;
            bool generatedFloorTrapDetection = (detectTrapsScroll || detectTrapsPotion) && generatedFloorShape && generatedFloorEmptyActorList;
            bool generatedFloorMonsterDetection = (detectMonsters || detectMonstersScroll) && generatedFloorShape && generatedFloorEmptyActorList;
            bool generatedFloorLevitation = (levitationPotion || levitationScroll) && generatedFloorShape && generatedFloorEmptyActorList;
            int resistanceCounterOffset = resistancePotion ? 0x4A1E + resistancePotionIndex * 2 : -1;
            bool generatedFloorResistance = resistancePotion && generatedFloorShape && generatedFloorEmptyActorList &&
                world.Player.Data.AsSpan(0x4F1E, 10).IndexOfAnyExcept((byte)0) < 0 && Word(world.Player.Data, 0x4DEC) == 0 &&
                Word(world.Player.Data, resistanceCounterOffset) == 0;
            int resistanceEffectType = resistancePotion ? 35 + resistancePotionIndex : -1;
            bool generatedFloorResistanceStack = resistancePotion && generatedFloorShape && generatedFloorEmptyActorList &&
                Word(world.Player.Data, 0x4F1E) == 30 && Word(world.Player.Data, 0x4F20) == resistanceEffectType &&
                Word(world.Player.Data, 0x4F22) == 0xFFFF && Word(world.Player.Data, 0x4F24) == 0 &&
                Word(world.Player.Data, 0x4F26) == 0 && Word(world.Player.Data, 0x4DEC) == 0 &&
                Word(world.Player.Data, resistanceCounterOffset) == 1;
            byte[]? resistanceQueueRecord = null;
            ushort resistanceQueueHandle = Word(world.Player.Data, 0x4DEC);
            if (resistancePotion && resistanceQueueHandle != 0)
                source.Records.TryGetValue(resistanceQueueHandle, out resistanceQueueRecord);
            bool onePendingResistance = resistanceQueueRecord is { Length: 14 } &&
                Word(resistanceQueueRecord, 0) == 1 && Word(resistanceQueueRecord, 2) == 1 &&
                Word(resistanceQueueRecord, 4) == 0 && Word(resistanceQueueRecord, 6) == resistanceEffectType &&
                Word(resistanceQueueRecord, 8) == 0xFFFF && Word(resistanceQueueRecord, 10) == 0 && Word(resistanceQueueRecord, 12) == 0;
            bool generatedFloorResistanceThirdStack = resistancePotion && generatedFloorShape && generatedFloorEmptyActorList &&
                Word(world.Player.Data, 0x4F1E) == 29 && Word(world.Player.Data, 0x4F20) == resistanceEffectType &&
                Word(world.Player.Data, 0x4F22) == 0xFFFF && Word(world.Player.Data, 0x4F24) == 0 &&
                Word(world.Player.Data, 0x4F26) == 0 && onePendingResistance &&
                Word(world.Player.Data, resistanceCounterOffset) == 2;
            bool generatedFloorBlindness = type102Potion && generatedFloorShape && generatedFloorEmptyActorList &&
                world.Player.Data.AsSpan(0x4F1E, 10).IndexOfAnyExcept((byte)0) < 0 && Word(world.Player.Data, 0x4DEC) == 0;
            bool generatedFloorBlindnessStack = type102Potion && generatedFloorShape && generatedFloorEmptyActorList &&
                Word(world.Player.Data, 0x4F1E) == 30 && Word(world.Player.Data, 0x4F20) == 102 &&
                Word(world.Player.Data, 0x4F22) == 0xffff && Word(world.Player.Data, 0x4F24) == 0 &&
                Word(world.Player.Data, 0x4F26) == 0 && Word(world.Player.Data, 0x4DEC) == 0;
            bool generatedFloorTrueSight = trueSightPotion && generatedFloorShape && generatedFloorEmptyActorList &&
                world.Player.Data.AsSpan(0x4F1E, 10).IndexOfAnyExcept((byte)0) < 0 && Word(world.Player.Data, 0x4DEC) == 0 &&
                Word(world.Player.Data, 0x4A46) == 0;
            bool generatedFloorTrueSightStack = trueSightPotion && generatedFloorShape && generatedFloorEmptyActorList &&
                Word(world.Player.Data, 0x4F1E) == 30 && Word(world.Player.Data, 0x4F20) == 73 &&
                Word(world.Player.Data, 0x4F22) == 0xffff && Word(world.Player.Data, 0x4F24) == 0 &&
                Word(world.Player.Data, 0x4F26) == 0 && Word(world.Player.Data, 0x4DEC) == 0 &&
                Word(world.Player.Data, 0x4A46) == 1;
            bool generatedFloorInvisibility = invisibilityPotion && generatedFloorShape && generatedFloorEmptyActorList &&
                world.Player.Data.AsSpan(0x4F1E, 10).IndexOfAnyExcept((byte)0) < 0 && Word(world.Player.Data, 0x4DEC) == 0 &&
                Word(world.Player.Data, 0x4A42) == 0;
            bool generatedFloorInvisibilityStack = invisibilityPotion && generatedFloorShape && generatedFloorEmptyActorList &&
                Word(world.Player.Data, 0x4F1E) == 30 && Word(world.Player.Data, 0x4F20) == 71 &&
                Word(world.Player.Data, 0x4F22) == 0xffff && Word(world.Player.Data, 0x4F24) == 0 &&
                Word(world.Player.Data, 0x4F26) == 0 && Word(world.Player.Data, 0x4DEC) == 0 &&
                Word(world.Player.Data, 0x4A42) == 1;
            byte[] itemRecord = source.Record(handle);
            ushort currentHp = Word(world.Player.Data, 0x4E02), maxHp = Word(world.Player.Data, 0x4E04);
            bool generatedFloorHealing = healingItem && generatedFloorShape && generatedFloorEmptyActorList &&
                maxHp != 0 && currentHp <= maxHp;
            if (!(level == 2 && world.Width == 25 && world.Height == 25 && !type102Potion && !trueSightPotion && !invisibilityPotion && !resistancePotion || generatedTeleportTarget || generatedFloorWater || generatedFloorHealing || generatedFloorMana || generatedFloorPoison || generatedFloorAttributeChange || generatedFloorRestoreAttribute || generatedFloorMapScroll || generatedFloorObjectDetection || generatedFloorTrapDetection || generatedFloorMonsterDetection || generatedFloorLevitation || generatedFloorResistance || generatedFloorResistanceStack || generatedFloorResistanceThirdStack || generatedFloorBlindness || generatedFloorBlindnessStack || generatedFloorTrueSight || generatedFloorInvisibility || generatedFloorTrueSightStack || generatedFloorInvisibilityStack) ||
                Word(source.Record(source.PlayerHandle), 0x3F) != bag || world.Player.Data[0x4FCE] != 0)
                throw new NotSupportedException("C2 item use is recovered only for level two, captured generated-floor water/healing/mana/poison-cure/attribute-change/restore-attribute/map-scroll/object-detection/trap-detection/monster-detection/levitation/blindness/true-sight/invisibility cases on levels3-5, and captured Scroll of Teleport routes on levels3-5.");

            RecoveredEpisodeTwoStartWorld stagedWorld = CloneWorld(world);
            var items = new ItemStore(stagedWorld, image);
            byte[] data = stagedWorld.Player.Data;
            string[] restoreAttributeMessages = [];
            string[] attributeChangeMessages = [];
            if (Word(data, 0x4E1A) != 100 || Word(data, 0x4E1C) != 100 ||
                Word(data, 0x4DEC) != 0 && !generatedFloorResistanceThirdStack || Word(data, 0x425A) != 0 || Word(data, 0x4EE6) != 0 ||
                Word(data, 0x3D98 + 2 * 0x24) != 0)
                throw new NotSupportedException("C2 potion-use time is not recovered with the current effects or level-spawn state.");

            if (teleportScroll)
            {
                EpisodeTwoItemKnowledgeRules.Apply(2, data, items.Record(handle));
                ushort load = Word(data, 0x4D18);
                items.Remove(bag, handle); items.FreeInventory(handle);
                BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4D18), load);
                BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x0098), 6);
                BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x0238), 0x29);
                BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x023C), 100);
                BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x074E), 6);
                data[0x4FCE] = 1;
                pendingClairvoyanceTarget = true;
                HashSet<ushort> pendingObjects = stagedWorld.ObjectHandles.Values.ToHashSet();
                world = stagedWorld with { Player = stagedWorld.Player with { Items = items.Records.Where(pair => !pendingObjects.Contains(pair.Key)).ToDictionary(pair => pair.Key, pair => pair.Value) } };
                return new(ReadState(), ["Command Pending: Magic Spell..."]);
            }

            if (phaseDoor)
            {
                uint random = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x4FCA));
                EpisodeTwoPhaseDoorRules.Apply(data, tileDefinitions, tileCategories, tileRevealMarkers, stagedWorld.MapObjects, ref random);
                BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x4FCA), random);
            }
            if (mapQuadrant || mapLevel)
                MapMappingRules.RevealEpisodeTwo(data.AsSpan(0x0CF2, 0x3000), world.Width, world.Height,
                    new(data[0x4E23], data[0x4E22]), terrainDefinitions, mapLevel);
            bool announceLevitation = true;
            bool announceDetectMonsters = true;
            bool addDetectMonstersExpiry = false;
            bool advanceStatusStackExpiry = generatedFloorBlindnessStack || generatedFloorTrueSightStack || generatedFloorInvisibilityStack || generatedFloorResistanceStack;
            if (levitationPotion || levitationScroll)
                announceLevitation = EpisodeTwoItemUseRules.ApplyLevitation(data, items, levitationScroll);
            if (type102Potion)
            {
                if (generatedFloorBlindnessStack) EpisodeTwoItemUseRules.ApplyType102PotionStack(data, items);
                else EpisodeTwoItemUseRules.ApplyType102Potion(data, items);
            }
            if (trueSightPotion) EpisodeTwoItemUseRules.ApplyTrueSightPotion(data, items);
            if (invisibilityPotion) EpisodeTwoItemUseRules.ApplyInvisibilityPotion(data, items);
            if (generatedFloorResistance || generatedFloorResistanceStack || generatedFloorResistanceThirdStack)
                EpisodeTwoItemUseRules.ApplyResistancePotion(data, items, resistancePotionIndex);
            if (detectTrapsScroll || detectTrapsPotion)
            {
                uint random = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x4FCA));
                EpisodeTwoTrapDetectionRules.Apply(data, tileCategories, ref random);
                BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x4FCA), random);
            }
            if (detectMonsters)
            {
                announceDetectMonsters = EpisodeTwoItemUseRules.ApplyDetectMonstersPotion(data);
                addDetectMonstersExpiry = !announceDetectMonsters;
            }
            else if (detectMonstersScroll) EpisodeTwoItemUseRules.ApplyDetectMonstersScroll(data);
            if (detectObjects || detectObjectsScroll)
            {
                var floorContents = new ushort[256];
                foreach (var pair in stagedWorld.MapObjects) floorContents[pair.Key] = Word(pair.Value, 2);
                ObjectDetectionRules.Reveal(data.AsSpan(0x0CF2, 0x3000), world.Width, world.Height, floorContents);
            }
            if (healingItem)
            {
                ushort health = Word(data, 0x4E02), maximumHealth = Word(data, 0x4E04);
                if (maximumHealth == 0 || health > maximumHealth)
                    throw new NotSupportedException("C2 healing-item use requires valid current and maximum health.");
                ushort healed = HealingItemRules.Heal(items.Record(handle), health, maximumHealth);
                BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4E02), healed);
            }
            if (restoreMana)
            {
                byte[] potion = items.Record(handle);
                short maximumMana = SignedWord(data, 0x4E08);
                if (maximumMana < 0)
                    throw new NotSupportedException("C2 mana potion use with negative maximum mana is not recovered.");
                short mana = SignedWord(data, 0x4E06);
                short restored = ManaRestorationItemRules.Restore(potion, mana, maximumMana, out _);
                BinaryPrimitives.WriteInt16LittleEndian(data.AsSpan(0x4E06), restored);
            }
            if (restoreAttributePotion) restoreAttributeMessages = EpisodeTwoItemUseRules.ApplyRestoreAttribute(data, restoreAttribute, items);
            if (attributeChangePotion)
                attributeChangeMessages = EpisodeTwoItemUseRules.ApplyAttributeChangePotion(data, changedAttribute, increaseAttribute, items);
            if (neutralizePoison) EpisodeTwoItemUseRules.ApplyNeutralizePoison(data, items);
            string spellMessage = "";
            if (spellLearningBook)
            {
                Span<short> slots = stackalloc short[10];
                for (int i = 0; i < slots.Length; i++) slots[i] = unchecked((short)Word(data, 0x73A + i * 2));
                var learned = SpellLearningRules.Learn(data.AsSpan(0x558, 432), slots,
                    Word(items.Record(handle), 16), Word(data, 0x4E0A));
                for (int i = 0; i < slots.Length; i++)
                    BinaryPrimitives.WriteInt16LittleEndian(data.AsSpan(0x73A + i * 2), slots[i]);
                spellMessage = learned.NewlyLearned
                    ? "You learn the spell of " + EpisodeTwoTableItemNameRecovery.ReadSpellName(image, learned.Index!.Value)
                    : learned.Message switch
                    {
                        0 => "",
                        0x209 => "You already know the spell",
                        _ => throw new NotSupportedException("C2 spell-learning message is not recovered.")
                    };
            }
            bool consumedDetectPotionForQueue = false;
            if (addDetectMonstersExpiry)
            {
                items.Remove(bag, handle);
                items.FreeInventory(handle);
                PlayerExpiryQueue.InsertEpisodeTwoDetectMonsters(data, items, 30);
                consumedDetectPotionForQueue = true;
            }
            if (data[0x4FCE] == 4) AdvanceDeadActionClock(data, 100);
            else if (addDetectMonstersExpiry || advanceStatusStackExpiry)
            {
                AdvanceCalendar(data, 100, allowKnownDayEffectTick: true,
                    advancePlayerExpiry: days =>
                    {
                        if (days != 1)
                            throw new NotSupportedException("C2 stacked potion time supports only the captured one-day rollover.");
                        string[] expired = PlayerExpiryQueue.AdvanceEpisodeTwo(data, items, days);
                        if (expired.Length != 0)
                            throw new NotSupportedException("C2 stacked potion expiry during use time is not recovered.");
                    });
            }
            else AdvanceCalendar(data, 100);
            if (generatedFloorWater || generatedFloorHealing || generatedFloorMana || generatedFloorPoison || generatedFloorAttributeChange || generatedFloorRestoreAttribute || generatedFloorMapScroll || generatedFloorObjectDetection || generatedFloorTrapDetection || generatedFloorMonsterDetection || generatedFloorLevitation || generatedFloorResistance || generatedFloorResistanceStack || generatedFloorResistanceThirdStack || generatedFloorBlindness || generatedFloorBlindnessStack || generatedFloorTrueSight || generatedFloorInvisibility || generatedFloorTrueSightStack || generatedFloorInvisibilityStack)
            {
                var actorMessages = new List<string>();
                if (Word(data, 0x4FD2) != 0 ||
                    !RunGeneratedFloorActors(data, stagedWorld, items, [], new(data[0x4E23], data[0x4E22]), actorMessages, out _) ||
                    actorMessages.Count != 0)
                    throw new NotSupportedException("C2 generated-floor potion use requires the captured empty scheduled-actor list.");
            }
            else
            {
                byte[][] actors = ReadScheduledActors(data, items);
                if (!EpisodeTwoLevelTwoRecovery.TryRunClockOnlyDefaultActors(image, data, actors))
                    throw new NotSupportedException("C2 potion-use time requires inactive, non-waking default-dispatch creatures.");
            }

            if (detectMonsters || detectMonstersScroll || detectObjects || detectObjectsScroll || detectTrapsScroll || detectTrapsPotion || mapQuadrant || mapLevel || spellLearningBook || levitationPotion || levitationScroll || type102Potion || trueSightPotion || invisibilityPotion || resistancePotion || phaseDoor || distillationOfWater || healingItem || restoreMana || neutralizePoison || restoreAttributePotion || attributeChangePotion)
            {
                if (detectMonstersScroll || detectObjects || detectObjectsScroll || detectTrapsScroll || detectTrapsPotion || mapQuadrant || mapLevel || spellLearningBook || levitationPotion || levitationScroll || type102Potion || trueSightPotion || invisibilityPotion || resistancePotion || phaseDoor || distillationOfWater || healingItem || restoreMana || neutralizePoison || restoreAttributePotion || attributeChangePotion)
                    EpisodeTwoItemKnowledgeRules.Apply(2, data, items.Record(handle));
                if (!consumedDetectPotionForQueue)
                {
                    items.Remove(bag, handle);
                    items.FreeInventory(handle);
                }
            }
            HashSet<ushort> objectHandles = stagedWorld.ObjectHandles.Values.ToHashSet();
            world = stagedWorld with
            {
                Player = stagedWorld.Player with
                {
                    Items = items.Records.Where(pair => !objectHandles.Contains(pair.Key))
                        .ToDictionary(pair => pair.Key, pair => pair.Value)
                }
            };
            string message = phaseDoor || type102Potion || trueSightPotion || invisibilityPotion ? "" : resistancePotion ? EpisodeTwoItemUseRules.ResistancePotionMessage(resistancePotionIndex) : spellLearningBook ? spellMessage : levitationPotion || levitationScroll ? announceLevitation ? "You float into the air!" : "" : detectMonsters || detectMonstersScroll ? announceDetectMonsters ? "You sense monsters" : "" : detectObjects || detectObjectsScroll ? "You sense objects" : detectTrapsScroll || detectTrapsPotion ? "You sense traps" : mapQuadrant || mapLevel ? "You feel knowledgable!" :
                healingItem ? "You feel healthier!" : restoreMana ? "You feel full of mystic power!" : restoreAttributePotion || attributeChangePotion ? "" : neutralizePoison ? EpisodeTwoItemUseRules.NeutralizePoisonMessage :
                EpisodeTwoItemUseRules.NoEffectMessage;
            string[] messages = restoreAttributePotion ? restoreAttributeMessages : attributeChangePotion ? attributeChangeMessages : message.Length == 0 ? [] : [message];
            return new(ReadState(), messages);
        }
    }

    public EpisodeTwoItemUseResult CompleteClairvoyanceTarget(int x, int y)
    {
        lock (gate)
        {
            RequireNoPendingLevelUpChoice();
            if (!pendingClairvoyanceTarget || Word(world.Player.Data, 0x0098) != 6 || Word(world.Player.Data, 0x074E) != 6)
                throw new ArgumentException("No Scroll of Teleport target is pending.");
            if ((uint)x >= world.Width || (uint)y >= world.Height) throw new ArgumentOutOfRangeException(nameof(x));
            RecoveredEpisodeTwoStartWorld stagedWorld = CloneWorld(world);
            byte[] data = stagedWorld.Player.Data;
            var items = new ItemStore(stagedWorld, image);
            EpisodeTwoClairvoyanceRules.Reveal(data.AsSpan(0x0CF2, 0x3000), world.Width, world.Height,
                new((short)x, (short)y), terrainDefinitions);
            List<string> resultMessages = ["You feel clairvoyant!"];
            if (!pendingClairvoyanceSpellTarget)
            {
                ushort level = Word(data, 0x0096);
                bool generatedDungeon = level is >= 3 and <= 5 && world.Width == 24 + level * 8 && world.Height == world.Width;
                if (generatedDungeon)
                {
                    ItemStore.Put(data, 0x3D92, (ushort)0);
                    ItemStore.Put(data, 0x4CEE, (ushort)0);
                    ItemStore.Put(data, 0x4EE4, checked((ushort)world.Width));
                    ItemStore.Put(data, 0x3D06, checked((ushort)world.Height));
                    ItemStore.Put(data, 0x4A64, checked((ushort)world.Width));
                    ItemStore.Put(data, 0x4E6E, checked((ushort)world.Height));
                    ItemStore.Put(data, 0x4232, checked((ushort)(world.Width * 32)));
                    ItemStore.Put(data, 0x4234, checked((ushort)(world.Height * 32)));
                }
                AdvanceCalendar(data, 100);
                if (generatedDungeon)
                {
                    List<string> actorMessages = [];
                    if (!RunGeneratedFloorActors(data, stagedWorld, items, ReadScheduledActors(data, items),
                            new(data[0x4E23], data[0x4E22]), actorMessages, out _))
                        throw new NotSupportedException("C2 generated-floor target time reached an unrecovered actor turn.");
                    resultMessages.AddRange(actorMessages);
                }
                else if (!EpisodeTwoLevelTwoRecovery.TryRunClockOnlyDefaultActors(image, data, ReadScheduledActors(data, items)))
                    throw new NotSupportedException("C2 target completion requires inactive, non-waking default-dispatch creatures.");
            }
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x0098), 0);
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x0238), 0);
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x074E), 0xFFFF);
            pendingClairvoyanceTarget = false;
            pendingClairvoyanceSpellTarget = false;
            world = stagedWorld;
            return new(ReadState(), resultMessages.ToArray());
        }
    }

    public EpisodeTwoItemUseResult CancelClairvoyanceTarget()
    {
        lock (gate)
        {
            RequireNoPendingLevelUpChoice();
            byte[] data = world.Player.Data;
            if (!pendingClairvoyanceTarget || Word(data, 0x0098) != 6 || Word(data, 0x074E) != 6)
                throw new ArgumentException("No Scroll of Teleport target is pending.");
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x0098), 0);
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x0238), 0);
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x074E), 0xFFFF);
            pendingClairvoyanceTarget = false;
            pendingClairvoyanceSpellTarget = false;
            return new(ReadState(), ["Command Aborted."]);
        }
    }

    public EpisodeTwoSpellCastResult CompleteLightTarget(int x, int y)
    {
        lock (gate)
        {
            RequireNoPendingLevelUpChoice();
            byte[] current = world.Player.Data;
            if (!pendingLightTarget || Word(current, 0x0098) != 6 || Word(current, 0x0238) != 0x29 || Word(current, 0x074E) != 2)
                throw new ArgumentException("No Episode Two Light target is pending.");
            if ((uint)x >= world.Width || (uint)y >= world.Height) throw new ArgumentOutOfRangeException(nameof(x));
            ushort castingTime = Word(current, 0x023C);
            if (castingTime != 50) throw new NotSupportedException("C2 Light target time is recovered only for 50-unit casts.");

            RecoveredEpisodeTwoStartWorld stagedWorld = CloneWorld(world);
            byte[] data = stagedWorld.Player.Data;
            var items = new ItemStore(stagedWorld, image);
            byte[] map = data.AsSpan(0x0CF2, 0x3000).ToArray();
            LightSpellRules.Apply(map.AsSpan(0, world.Height * 192), world.Width, world.Height, new(data[0x4E23], data[0x4E22]),
                new((short)x, (short)y), tileRevealMarkers, tileDefinitions);
            AdvanceCalendar(data, castingTime);
            if (!EpisodeTwoLevelTwoRecovery.TryRunClockOnlyDefaultActors(image, data, ReadScheduledActors(data, items)))
                throw new NotSupportedException("C2 Light target time requires inactive, non-waking default-dispatch creatures.");
            map.CopyTo(data, 0x0CF2);
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x0098), 0);
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x0238), 0);
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x074E), 0xFFFF);
            pendingLightTarget = false;
            world = stagedWorld;
            return new(ReadState(), []);
        }
    }

    public EpisodeTwoSpellCastResult CancelLightTarget()
    {
        lock (gate)
        {
            RequireNoPendingLevelUpChoice();
            byte[] data = world.Player.Data;
            if (!pendingLightTarget || Word(data, 0x0098) != 6 || Word(data, 0x0238) != 0x29 || Word(data, 0x074E) != 2)
                throw new ArgumentException("No Episode Two Light target is pending.");
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x0098), 0);
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x0238), 0);
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x074E), 0xFFFF);
            pendingLightTarget = false;
            return new(ReadState(), ["Command Aborted."]);
        }
    }

    public EpisodeTwoSpellCastResult CompleteMagicArrowTarget(int x, int y)
    {
        lock (gate)
        {
            RequireNoPendingLevelUpChoice();
            byte[] current = world.Player.Data;
            ushort spellIndex = Word(current, 0x074E);
            bool coldBolt = spellIndex == 7;
            bool fireBolt = spellIndex == 15;
            bool lightningBolt = spellIndex == 16;
            bool coldBall = spellIndex == 13;
            bool fireball = spellIndex == 28;
            bool ballLightning = spellIndex == 29;
            bool areaDamage = coldBall || fireball || ballLightning;
            string areaSpellName = coldBall ? "Cold Ball" : fireball ? "Fireball" : "Ball Lightning";
            bool sleepMonster = spellIndex == 23;
            bool slowMonster = spellIndex == 24;
            bool hasteMonster = spellIndex == 33;
            bool teleportAway = spellIndex == 34;
            bool cloneMonster = spellIndex == 35;
            bool transmogrifyMonster = spellIndex == 31;
            bool areaSpellSplash = areaDamage && current[0x4E23] == 2 && current[0x4E22] == 13;
            if (!pendingMagicArrowTarget || Word(current, 0x0098) != 6 || Word(current, 0x0238) != 0x29 || spellIndex is not (3 or 7 or 13 or 15 or 16 or 23 or 24 or 28 or 29 or 31 or 33 or 34 or 35))
                throw new ArgumentException("No Episode Two projectile spell target is pending.");
            if ((uint)x >= world.Width || (uint)y >= world.Height) throw new ArgumentOutOfRangeException(nameof(x));
            if (Word(current, 0x023C) != 50) throw new NotSupportedException("C2 projectile target time is recovered only for 50-unit casts.");

            RecoveredEpisodeTwoStartWorld stagedWorld = CloneWorld(world);
            byte[] data = stagedWorld.Player.Data;
            MapPosition origin = new(data[0x4E23], data[0x4E22]);
            MapPosition target = new((short)x, (short)y);
            byte[] map = data.AsSpan(0x0CF2, 0x3000).ToArray();
            MapPosition point = SpellTargetRules.Clip(origin, target, position =>
            {
                int cell = (position.Y * 64 + position.X) * 3;
                byte objectIndex = map[cell + 2];
                if ((tileDefinitions[map[cell]] & 0x40) != 0) return true;
                if (objectIndex == 0) return false;
                if (!stagedWorld.MapObjects.TryGetValue(objectIndex, out byte[]? mapObject))
                    throw new NotSupportedException("C2 Magic Arrow ray crosses an unresolved map object.");
                return ItemStore.Word(mapObject, 0) != 0;
            });
            int targetCell = (point.Y * 64 + point.X) * 3;
            byte targetObject = map[targetCell + 2];
            if ((slowMonster || hasteMonster) && (x != 1 || y != 13 || origin != new MapPosition(3, 14) || targetObject == 0 || map[targetCell] != 0x0a))
                throw new NotSupportedException($"C2 {(hasteMonster ? "Haste Monster" : "Slow Monster")} target completion is recovered only for the captured level-two Huge Ogre.");
            if (teleportAway && (x != 1 || y != 13 || origin != new MapPosition(3, 14) || targetObject == 0 || map[targetCell] != 0x0a))
                throw new NotSupportedException("C2 Teleport Away target completion is recovered only for the captured level-two Huge Ogre.");
            if (cloneMonster && (x != 1 || y != 13 || origin != new MapPosition(3, 14) || targetObject == 0 || map[targetCell] != 0x0a))
                throw new NotSupportedException("C2 Clone Monster target completion is recovered only for the captured level-two Huge Ogre.");
            if (transmogrifyMonster && (x != 1 || y != 13 || origin != new MapPosition(5, 13) || targetObject == 0 || map[targetCell] != 0x0a))
                throw new NotSupportedException("C2 Transmogrify Monster target completion is recovered only for the captured level-two Huge Ogre.");
            if (sleepMonster && (x != 1 || y != 13 || origin != new MapPosition(3, 14) || targetObject == 0 || map[targetCell] != 0x0a))
                throw new NotSupportedException("C2 Sleep Monster target completion is recovered only for the captured level-two Huge Ogre.");
            if (areaDamage && (x != 1 || y != 13 || (origin != new MapPosition(3, 14) && origin != new MapPosition(2, 13)) || targetObject == 0 || map[targetCell] != 0x0a))
                throw new NotSupportedException($"C2 {areaSpellName} target completion is recovered only for the captured level-two Huge Ogre blast.");
            if ((coldBolt || fireBolt || lightningBolt) && (targetObject == 0 || map[targetCell] != 0x0a))
                throw new NotSupportedException(coldBolt ? "C2 Cold Bolt target completion is recovered only for the captured adjacent Huge Ogre."
                    : fireBolt ? "C2 Fire Bolt target completion is recovered only for the captured adjacent Huge Ogre."
                    : "C2 Lightning Bolt target completion is recovered only for the captured adjacent Huge Ogre.");
            string? creatureMessage = null;
            byte[]? creature = null;
            if (targetObject != 0)
            {
                if (!stagedWorld.MapObjects.TryGetValue(targetObject, out byte[]? mapObject))
                    throw new NotSupportedException("C2 Magic Arrow target object is unresolved.");
                ushort handle = ItemStore.Word(mapObject, 0);
                if (handle != 0)
                {
                    var targetItems = new ItemStore(stagedWorld, image);
                    creature = targetItems.Record(handle);
                    ushort distance = (ushort)MovementRules.GetDistance(point, origin);
                    uint random = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x4FCA));
                    if (sleepMonster)
                    {
                        if (creature.Length != 38 || creature[1] != 19 || distance != 2 ||
                            Word(creature, 2) != 31 || Word(creature, 4) != 31 || Word(creature, 10) != 0x0e ||
                            BinaryPrimitives.ReadUInt32LittleEndian(creature.AsSpan(14)) != 0x65a || creature[27] != 0 ||
                            BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x425a)) != 0 ||
                            data.AsSpan(0x4EE6, 10).IndexOfAnyExcept((byte)0) >= 0)
                            throw new NotSupportedException("C2 Sleep Monster effect is recovered only for the captured unslept Huge Ogre and empty effect queue.");
                        ItemStore.Put(creature, 10, 0x020e);
                        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4EE6), 10);
                        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4EE8), 0x8c);
                        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4EEA), handle);
                        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x4EEC), 0);
                        creatureMessage = "You see the Huge Ogre fall asleep!";
                    }
                    else if (slowMonster)
                    {
                        if (creature.Length != 38 || creature[1] != 19 || distance != 2 ||
                            Word(creature, 2) != 31 || Word(creature, 4) != 31 || Word(creature, 10) != 0x0e ||
                            creature[6] != 0x23 || creature[7] != 0x32 ||
                            BinaryPrimitives.ReadUInt32LittleEndian(creature.AsSpan(14)) != 0x65a || creature[27] != 0 ||
                            BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x425a)) != 0 ||
                            data.AsSpan(0x4EE6, 10).IndexOfAnyExcept((byte)0) >= 0)
                            throw new NotSupportedException("C2 Slow Monster effect is recovered only for the captured unslowed Huge Ogre and empty effect queue.");
                        MagicArrowRules.ReactToHit(creature, origin);
                        creature[7] = 0x64;
                        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4EE6), 10);
                        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4EE8), 0x8d);
                        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4EEA), handle);
                        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4EEC), 0xffce);
                        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4EEE), 0);
                        creatureMessage = "You see the Huge Ogre slow down!";
                    }
                    else if (hasteMonster)
                    {
                        if (creature.Length != 38 || creature[1] != 19 || distance != 2 ||
                            Word(creature, 2) != 31 || Word(creature, 4) != 31 || Word(creature, 10) != 0x0e ||
                            creature[6] != 0x23 || creature[7] != 0x32 ||
                            BinaryPrimitives.ReadUInt32LittleEndian(creature.AsSpan(14)) != 0x65a || creature[27] != 0 ||
                            BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x425a)) != 0 ||
                            data.AsSpan(0x4EE6, 10).IndexOfAnyExcept((byte)0) >= 0)
                            throw new NotSupportedException("C2 Haste Monster effect is recovered only for the captured unslowed Huge Ogre and empty effect queue.");
                        MagicArrowRules.ReactToHit(creature, origin);
                        creature[6] = 0x55;
                        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4EE6), 10);
                        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4EE8), 0x8e);
                        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4EEA), handle);
                        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4EEC), 0xffce);
                        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4EEE), 0);
                        creatureMessage = "You see the Huge Ogre speed up!";
                    }
                    else if (teleportAway)
                    {
                        if (creature.Length != 38 || creature[1] != 19 || distance != 2 ||
                            Word(creature, 2) != 31 || Word(creature, 4) != 31 || Word(creature, 10) != 0x0e ||
                            creature[6] != 0x23 || creature[7] != 0x32 ||
                            BinaryPrimitives.ReadUInt32LittleEndian(creature.AsSpan(14)) != 0x65a || creature[27] != 0 ||
                            BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x425a)) != 0 ||
                            data.AsSpan(0x4EE6, 10).IndexOfAnyExcept((byte)0) >= 0)
                            throw new NotSupportedException("C2 Teleport Away is recovered only for the captured unslowed Huge Ogre and empty effect queues.");
                        MagicArrowRules.ReactToHit(creature, origin);
                        uint relocationRandom = random;
                        (int destinationX, int destinationY) = EpisodeTwoTeleportRules.FindDestination(data, tileDefinitions,
                            tileCategories, stagedWorld.MapObjects, creature[23], creature[22], ref relocationRandom);
                        int destinationCell = (destinationY * 64 + destinationX) * 3;
                        EpisodeTwoLevelTwoRecovery.RelocateCapturedCreature(image, stagedWorld, creature, creature[23], creature[22],
                            checked((byte)destinationX), checked((byte)destinationY), map[targetCell], map[targetCell + 1],
                            map[destinationCell], map[destinationCell + 1], 0x65a, 0x6a1);
                        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x4FCA), relocationRandom);
                    }
                    else if (cloneMonster)
                    {
                        if (creature.Length != 38 || creature[1] != 19 || distance != 2 ||
                            Word(creature, 2) != 31 || Word(creature, 4) != 31 || Word(creature, 10) != 0x0e ||
                            BinaryPrimitives.ReadUInt32LittleEndian(creature.AsSpan(14)) != 0x65a || creature[27] != 0 ||
                            BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x425a)) != 0 ||
                            data.AsSpan(0x4EE6, 10).IndexOfAnyExcept((byte)0) >= 0)
                            throw new NotSupportedException("C2 Clone Monster is recovered only for the captured dormant Huge Ogre and empty effect queues.");
                        creature[10] = (byte)((creature[10] | 0x85) & 0xf7);
                        creature[26] = unchecked((byte)(creature[26] - 10));
                        creature[24] = data[0x4E22]; creature[25] = data[0x4E23];
                        stagedWorld = CreateCapturedOgreClone(image, stagedWorld, targetItems, creature, ref random);
                        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x4FCA), random);
                    }
                    else if (transmogrifyMonster)
                    {
                        if (creature.Length != 38 || creature[1] != 19 || distance != 4 ||
                            Word(creature, 2) != 31 || Word(creature, 4) != 31 || Word(creature, 10) != 0x0e ||
                            BinaryPrimitives.ReadUInt32LittleEndian(creature.AsSpan(14)) != 0x65a || creature[27] != 0 ||
                            data[0x4E23] != 5 || data[0x4E22] != 13 || data[0x4FCE] != 1 ||
                            BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x425a)) != 0 ||
                            data.AsSpan(0x4EE6, 10).IndexOfAnyExcept((byte)0) >= 0)
                            throw new NotSupportedException("C2 Transmogrify Monster is recovered only for the captured level-two Huge Ogre at four cells.");
                        if (!stagedWorld.MapObjects.TryGetValue(targetObject, out byte[]? oldMapObject) ||
                            ItemStore.Word(oldMapObject, 0) != ItemStore.Word(creature, 28))
                            throw new NotSupportedException("C2 Transmogrify Monster map object differs from the captured Huge Ogre.");
                        stagedWorld = CreateTransmogrifiedActor(image, stagedWorld, targetItems, creature, targetObject, ref random);
                        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x4FCA), random);
                    }
                    else if (creature.Length != 38 || creature[1] != 19 || distance != (areaDamage ? (areaSpellSplash ? 1 : 2) : 1) ||
                        !MagicArrowRules.Hits(distance, ref random) || random != BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x4FCA)) ||
                        Word(creature, 2) != 31 || Word(creature, 4) != 31 || creature[10] != 0x0e ||
                        BinaryPrimitives.ReadUInt32LittleEndian(creature.AsSpan(14)) != 0x65a || creature[27] != 0)
                        throw new NotSupportedException("C2 projectile creature effects are recovered only for the captured adjacent Huge Ogre.");
                    if (!sleepMonster && !slowMonster && !hasteMonster && !teleportAway && !cloneMonster && !transmogrifyMonster)
                    {
                        byte[] creatureData = image.Data(image.Segments[15]);
                        int speciesOffset = creature[1] * 0x12;
                        ushort traits = ItemStore.Word(creatureData, 0xc7 + speciesOffset);
                        ushort secondaryTraits = ItemStore.Word(creatureData, 0xc9 + speciesOffset);
                        byte attackType = coldBolt || coldBall ? (byte)2 : fireBolt || fireball ? (byte)1 : lightningBolt || ballLightning ? (byte)4 : (byte)19;
                        byte baseDamage = coldBolt ? (byte)8 : coldBall ? (byte)16 : fireball ? (byte)20 : ballLightning ? (byte)18 : fireBolt ? (byte)12 : lightningBolt ? (byte)10 : (byte)6;
                        if (CreatureDamageRules.IsImmune(attackType, traits, secondaryTraits))
                            throw new NotSupportedException("C2 projectile immunity text is not recovered for this creature.");
                        CreatureDamage damage = CreatureDamageRules.Modify(attackType, baseDamage, traits,
                            ItemStore.Word(creatureData, 0xcb + speciesOffset));
                        if (damage.Amount != baseDamage) throw new NotSupportedException("C2 Huge Ogre projectile damage differs from the native trace.");
                        MagicArrowRules.ReactToHit(creature, origin);
                        ItemStore.Put(creature, 2, unchecked((ushort)(Word(creature, 2) - damage.Amount)));
                        creatureMessage = areaDamage ? $"The {areaSpellName} hit the Huge Ogre!" : coldBolt ? EpisodeTwoPlayerAttackTextRecovery.ReadColdBoltHit(image, creature[1]) :
                            fireBolt ? EpisodeTwoPlayerAttackTextRecovery.ReadFireBoltHit(image, creature[1]) :
                            lightningBolt ? EpisodeTwoPlayerAttackTextRecovery.ReadLightningBoltHit(image, creature[1]) :
                            EpisodeTwoPlayerAttackTextRecovery.ReadMagicArrowHit(image, creature[1]);
                    }
                }
            }
            var messages = new List<string>();
            if (!teleportAway && !cloneMonster && !transmogrifyMonster)
            {
                if (creatureMessage is null)
                    messages.Add(map[targetCell] switch
                    {
                        0 => "The Magic Arrow hit the wall!",
                        16 => "The Magic Arrow hits the door!",
                        _ => "The Magic Arrow expodes in midair!"
                    });
                else messages.Add(creatureMessage);
            }
            if (areaSpellSplash)
            {
                if (SignedWord(data, 0x4E02) != 100 || SignedWord(data, 0x4E04) != 100)
                    throw new NotSupportedException($"C2 {areaSpellName} player splash damage is recovered only for the captured 100-health state.");
                BinaryPrimitives.WriteInt16LittleEndian(data.AsSpan(0x4E02), coldBall ? (short)92 : fireball ? (short)90 : (short)91);
                messages.Add($"You were hit by a {areaSpellName}!");
            }

            uint previousClock = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x3D0A));
            var items = new ItemStore(stagedWorld, image);
            AdvanceCalendar(data, 50, messages.Add);
            byte[][] scheduledActors = ReadScheduledActors(data, items);
            if (creature is null)
            {
                if (!EpisodeTwoLevelTwoRecovery.TryRunClockOnlyDefaultActors(image, data, scheduledActors))
                    throw new NotSupportedException("C2 Magic Arrow target time requires inactive, non-waking default-dispatch creatures.");
            }
            else if (sleepMonster)
            {
                if (!EpisodeTwoLevelTwoRecovery.TryRunClockOnlyDefaultActors(image, data, scheduledActors))
                    throw new NotSupportedException("C2 Sleep Monster time requires its captured sleeping Huge Ogre and dormant actors.");
            }
            else if (slowMonster) EpisodeTwoLevelTwoRecovery.RunSlowMonsterOgreTurn(image, stagedWorld, scheduledActors);
            else if (hasteMonster) messages.Add(EpisodeTwoLevelTwoRecovery.RunHasteMonsterOgreTurn(image, stagedWorld, scheduledActors));
            else if (teleportAway) EpisodeTwoLevelTwoRecovery.RunTeleportAwayOgreTurn(image, stagedWorld, scheduledActors);
            else if (cloneMonster) EpisodeTwoLevelTwoRecovery.RunCloneMonsterOgreTurn(image, stagedWorld, scheduledActors);
            else if (transmogrifyMonster) EpisodeTwoLevelTwoRecovery.RunTransmogrifyNewActorTurn(image, stagedWorld, scheduledActors);
            else if (areaSpellSplash) messages.Add(EpisodeTwoLevelTwoRecovery.RunMagicArrowOgreRetaliation(image, stagedWorld, scheduledActors, previousClock, fireball ? (ushort)11 : ballLightning ? (ushort)13 : (ushort)15, coldBall ? (short)92 : fireball ? (short)90 : (short)91));
            else if (areaDamage && !areaSpellSplash) EpisodeTwoLevelTwoRecovery.RunColdBallOgrePursuit(image, stagedWorld, scheduledActors, previousClock, fireball ? (ushort)11 : ballLightning ? (ushort)13 : (ushort)15, fireball ? (short)93 : (short)94);
            else messages.Add(EpisodeTwoLevelTwoRecovery.RunMagicArrowOgreRetaliation(image, stagedWorld, scheduledActors,
                previousClock, fireBolt ? (ushort)19 : lightningBolt ? (ushort)21 : coldBolt ? (ushort)23 : (ushort)25));
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x0098), 0);
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x0238), 0);
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x074E), 0xFFFF);
            pendingMagicArrowTarget = false;
            HashSet<ushort> objectHandles = stagedWorld.ObjectHandles.Values.ToHashSet();
            world = stagedWorld with
            {
                Player = stagedWorld.Player with
                {
                    Items = items.Records.Where(pair => !objectHandles.Contains(pair.Key))
                        .ToDictionary(pair => pair.Key, pair => pair.Value)
                }
            };
            return new(ReadState(), messages.ToArray());
        }
    }

    public EpisodeTwoSpellCastResult CancelMagicArrowTarget()
    {
        lock (gate)
        {
            RequireNoPendingLevelUpChoice();
            byte[] data = world.Player.Data;
            if (!pendingMagicArrowTarget || Word(data, 0x0098) != 6 || Word(data, 0x0238) != 0x29 || Word(data, 0x074E) is not (3 or 7 or 13 or 15 or 16 or 23 or 24 or 28 or 29 or 31 or 33 or 34 or 35))
                throw new ArgumentException("No Episode Two projectile spell target is pending.");
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x0098), 0);
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x0238), 0);
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x074E), 0xFFFF);
            pendingMagicArrowTarget = false;
            return new(ReadState(), ["Command Aborted."]);
        }
    }

    public EpisodeTwoSpellCastResult CastSpell(int index, ushort? targetHandle = null, bool? continueOverdraw = null)
    {
        lock (gate)
        {
            RequireNoPendingLevelUpChoice();
            RequireNoGlobParalysisAction(world.Player.Data);
            if (storyPage != 0) throw new NotSupportedException("Close the story window before casting.");
            if (pendingClairvoyanceTarget || pendingLightTarget || pendingMagicArrowTarget) throw new NotSupportedException("Choose a map tile for the pending target first.");
            if (world.Player.Data[0x4FCE] == 4) throw new NotSupportedException("C2 spell casting after death is not recovered.");
            if ((uint)index >= 36) throw new ArgumentOutOfRangeException(nameof(index));
            if (index is not (0 or 1 or 2 or 3 or 4 or 5 or 6 or 7 or 8 or 9 or 10 or 11 or 12 or 13 or 14 or 15 or 16 or 17 or >= 18 and <= 24 or 25 or 26 or 27 or 28 or 29 or 30 or 31 or 32 or 33 or 34 or 35)) throw new NotSupportedException("This C2 spell cast effect is not recovered.");
            if (index is 10 or 17 && targetHandle is null || index is not (10 or 17) && targetHandle is not null)
                throw new ArgumentException(index == 10 ? "Choose an unidentified carried item." : index == 17 ? "Choose a cursed carried item." : "This spell does not take an item target.");
            if (index is >= 18 and <= 22)
            {
                byte[] player = world.Player.Data;
                if (!ResistanceSpellStateSupported(player, index))
                    throw new NotSupportedException("C2 resistance spell stacking and overlapping timers are not recovered.");
            }
            RecoveredEpisodeTwoStartWorld stagedWorld = CloneWorld(world);
            byte[] data = stagedWorld.Player.Data;
            int spell = 0x558 + index * 12;
            if (data[spell + 4] == 0xFF || data[spell + 4] == 0xFE && index is not (21 or 22)) throw new ArgumentException("This spell is not learned.");
            int manaCost = unchecked((sbyte)data[spell + 4]);
            int castingTime = Word(data, spell + 6);
            if (manaCost == 0 || (index is 6 or >= 18 and <= 20 && manaCost != 4) || (index is 21 or 22 && manaCost != -2) || castingTime != (index is 1 or 6 or 8 or 9 ? 300 : index is 10 or 17 ? 600 : 50))
                throw new NotSupportedException("This C2 spell cost or duration is not recovered.");
            if (index == 0 && manaCost != 1)
                throw new NotSupportedException("This C2 Heal Minor Wounds mana cost is not recovered.");
            if (index == 12 && manaCost != 4)
                throw new NotSupportedException("This C2 Neutralize Poison mana cost is not recovered.");
            if (index == 27 && manaCost != 7)
                throw new NotSupportedException("This C2 Heal Major Wounds mana cost is not recovered.");
            if (index == 30 && manaCost != 9)
                throw new NotSupportedException("This C2 Healing mana cost is not recovered.");
            if (index == 9 && manaCost != 3)
                throw new NotSupportedException("This C2 Detect Traps mana cost is not recovered.");
            if (index == 1 && manaCost != 1)
                throw new NotSupportedException("This C2 Detect Objects mana cost is not recovered.");
            if (index is 2 or 3 && manaCost != 1)
                throw new NotSupportedException("This C2 Light and Magic Arrow mana cost is not recovered.");
            if (index == 7 && manaCost != 3)
                throw new NotSupportedException("This C2 Cold Bolt mana cost is not recovered.");
            if (index == 13 && manaCost != 6)
                throw new NotSupportedException("This C2 Cold Ball mana cost is not recovered.");
            if (index == 23 && manaCost != 6)
                throw new NotSupportedException("This C2 Sleep Monster mana cost is not recovered.");
            if (index == 24 && manaCost != 6)
                throw new NotSupportedException("This C2 Slow Monster mana cost is not recovered.");
            if (index == 28 && manaCost != 7)
                throw new NotSupportedException("This C2 Fireball mana cost is not recovered.");
            if (index == 29 && manaCost != 6)
                throw new NotSupportedException("This C2 Ball Lightning mana cost is not recovered.");
            if (index == 33 && manaCost != 9)
                throw new NotSupportedException("This C2 Haste Monster mana cost is not recovered.");
            if (index == 34 && manaCost != 9)
                throw new NotSupportedException("This C2 Teleport Away mana cost is not recovered.");
            if (index == 35 && manaCost != 9)
                throw new NotSupportedException("This C2 Clone Monster mana cost is not recovered.");
            if (index == 15 && manaCost != 4)
                throw new NotSupportedException("This C2 Fire Bolt mana cost is not recovered.");
            if (index == 16 && manaCost != 4)
                throw new NotSupportedException("This C2 Lightning Bolt mana cost is not recovered.");
            if (index == 3 && castingTime != 50)
                throw new NotSupportedException("This C2 Magic Arrow cast time is not recovered.");
            if (index == 6 && manaCost != 4)
                throw new NotSupportedException("This C2 Clairvoyance mana cost is not recovered.");
            if (index == 5 && manaCost != 1)
                throw new NotSupportedException("This C2 Shield mana cost is not recovered.");
            if (index == 8 && manaCost != 3)
                throw new NotSupportedException("This C2 Detect Monsters mana cost is not recovered.");
            if (index == 10 && manaCost != 3)
                throw new NotSupportedException("This C2 Identify mana cost is not recovered.");
            if (index == 17 && manaCost != 4)
                throw new NotSupportedException("This C2 Remove Curse mana cost is not recovered.");
            if (index == 25 && manaCost != 4)
                throw new NotSupportedException("This C2 Teleport mana cost is not recovered.");
            if (index == 26 && manaCost != 4)
                throw new NotSupportedException("This C2 Rune of Return mana cost is not recovered.");
            if (index == 32 && manaCost != 9)
                throw new NotSupportedException("This C2 Create Traps mana cost is not recovered.");
            if (index == 31 && manaCost != 9)
                throw new NotSupportedException("This C2 Transmogrify Monster mana cost is not recovered.");
            short mana = SignedWord(data, 0x4E06);
            if (mana < manaCost && continueOverdraw is null)
                throw new NotSupportedException("C2 spell overdraw requires confirmation.");
            if (mana < manaCost && continueOverdraw == false)
                return new(ReadState(), []);
            if (index is 0 or 14 or 27 or 30)
            {
                short health = SignedWord(data, 0x4E02), maximumHealth = SignedWord(data, 0x4E04);
                if (health < 0 || maximumHealth <= 0 || health > maximumHealth || Word(data, 0x4E2E) != 0)
                    throw new NotSupportedException("This C2 healing spell player state is not recovered.");
            }
            else if (index == 11 && Word(data, 0x4E0A) > 0xFFF0)
                throw new NotSupportedException("C2 Levitation duration is outside the recovered range.");

            ItemStore items = new(stagedWorld, image);
            if (index == 26)
            {
                if (Word(data, 0x0096) > 2)
                    throw new NotSupportedException("C2 Rune of Return casting is recovered only on levels zero through two.");
                if (Word(data, 0x4F1E) != 0 || Word(data, 0x4DEC) != 0)
                    throw new NotSupportedException("C2 Rune of Return with an existing timed effect is not recovered.");
            }
            bool startLevelWithoutRoster = index == 26 && Word(data, 0x0096) is 0 or 1 && Word(data, 0x4FD2) == 0;
            bool runeBlockedByHelm = index == 26 && Carries(items, 9, 8);
            byte[]? identifiedItem = index == 10 ? FindIdentifyTarget(items, data, targetHandle!.Value) : null;
            byte[]? curseItem = index == 17 ? FindRemoveCurseTarget(items, targetHandle!.Value) : null;
            short manaAfter = unchecked((short)(mana - manaCost));
            if (index == 31 && manaAfter < 0)
                throw new NotSupportedException("C2 Transmogrify Monster low-mana overdraw is not recovered.");
            BinaryPrimitives.WriteInt16LittleEndian(data.AsSpan(0x4E06), manaAfter);
            List<string> overdrawMessages = [];
            if (manaAfter < 0)
            {
                uint random = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x4FCA));
                RandomStep roll = EpisodeTwoRandomRules.Next(random, 100);
                random = roll.State;
                if (roll.Value < unchecked((short)(manaAfter * -20)))
                {
                    roll = EpisodeTwoRandomRules.Next(random, 6);
                    random = roll.State;
                    overdrawMessages.AddRange(EpisodeTwoItemUseRules.ApplySpellConstitutionLoss(data, (ushort)(roll.Value + 5), items));
                }
                BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x4FCA), random);
            }
            if (index is 2 or 3 or 7 or 13 or 15 or 16 or 23 or 24 or 28 or 29 or 31 or 33 or 34 or 35)
            {
                if (data[0x4FCE] == 4)
                    throw new NotSupportedException("C2 targeted spell casting after fatal Constitution loss is not recovered.");
                BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x0098), 6);
                BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x0238), 0x29);
                BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x023C), checked((uint)castingTime));
                BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x074E), (ushort)index);
                data[0x4FCE] = 1;
                pendingLightTarget = index == 2;
                pendingMagicArrowTarget = index is 3 or 7 or 13 or 15 or 16 or 23 or 24 or 28 or 29 or 31 or 33 or 34 or 35;
                HashSet<ushort> pendingObjects = stagedWorld.ObjectHandles.Values.ToHashSet();
                world = stagedWorld with { Player = stagedWorld.Player with { Items = items.Records.Where(pair => !pendingObjects.Contains(pair.Key)).ToDictionary(pair => pair.Key, pair => pair.Value) } };
                return new(ReadState(), overdrawMessages.Concat(["Command Pending: Magic Spell..."]).ToArray());
            }
            if (data[0x4FCE] == 4)
            {
                if (index != 0 || castingTime != 50)
                    throw new NotSupportedException("C2 fatal overdraw time is recovered only for Heal Minor Wounds at 50 units.");
                data[0x4E2E] = 0;
                uint clock = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x3D0A));
                if (uint.MaxValue - clock < castingTime)
                    throw new NotSupportedException("C2 spell clock rollover after death is not recovered.");
                BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x3D0A), clock + (uint)castingTime);
                if (!startLevelWithoutRoster &&
                    !EpisodeTwoLevelTwoRecovery.TryRunClockOnlyDefaultActors(image, data, ReadScheduledActors(data, items)))
                    throw new NotSupportedException("C2 fatal spell overdraw requires inactive, non-waking default-dispatch creatures.");
            }
            else
            {
                AdvanceCalendar(data, checked((ushort)castingTime));
                if (!startLevelWithoutRoster &&
                    !EpisodeTwoLevelTwoRecovery.TryRunClockOnlyDefaultActors(image, data, ReadScheduledActors(data, items)))
                    throw new NotSupportedException("C2 spell time requires inactive, non-waking default-dispatch creatures.");
            }
            if (index == 6)
            {
                if (data[0x4FCE] == 4)
                    throw new NotSupportedException("C2 Clairvoyance targeting after fatal Constitution loss is not recovered.");
                BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x0098), 6);
                BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x0238), 0x29);
                BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x074E), 6);
                data[0x4FCE] = 1;
                pendingClairvoyanceTarget = true;
                pendingClairvoyanceSpellTarget = true;
                HashSet<ushort> pendingObjects = stagedWorld.ObjectHandles.Values.ToHashSet();
                world = stagedWorld with { Player = stagedWorld.Player with { Items = items.Records.Where(pair => !pendingObjects.Contains(pair.Key)).ToDictionary(pair => pair.Key, pair => pair.Value) } };
                return new(ReadState(), overdrawMessages.Concat(["Command Pending: Magic Spell..."]).ToArray());
            }
            bool detectMonstersNotice = false, shieldApplied = false;
            string? resistanceMessage = null;
            if (index == 0)
                BinaryPrimitives.WriteInt16LittleEndian(data.AsSpan(0x4E02), unchecked((short)SpellCastingRules.HealWounds(
                    unchecked((ushort)SignedWord(data, 0x4E02)), unchecked((ushort)SignedWord(data, 0x4E04)), 8, 20)));
            else if (index == 14)
                BinaryPrimitives.WriteInt16LittleEndian(data.AsSpan(0x4E02), unchecked((short)SpellCastingRules.HealWounds(
                    unchecked((ushort)SignedWord(data, 0x4E02)), unchecked((ushort)SignedWord(data, 0x4E04)), 16, 40)));
            else if (index == 27)
                BinaryPrimitives.WriteInt16LittleEndian(data.AsSpan(0x4E02), unchecked((short)SpellCastingRules.HealMajorWounds(
                    unchecked((ushort)SignedWord(data, 0x4E02)), unchecked((ushort)SignedWord(data, 0x4E04)))));
            else if (index == 30)
                BinaryPrimitives.WriteInt16LittleEndian(data.AsSpan(0x4E02), unchecked((short)SpellCastingRules.HealWounds(
                    unchecked((ushort)SignedWord(data, 0x4E02)), unchecked((ushort)SignedWord(data, 0x4E04)), 100, 100)));
            else if (index == 4)
            {
                uint random = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x4FCA));
                EpisodeTwoPhaseDoorRules.Apply(data, tileDefinitions, tileCategories, tileRevealMarkers, stagedWorld.MapObjects, ref random);
                BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x4FCA), random);
            }
            else if (index == 25)
            {
                uint random = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x4FCA));
                EpisodeTwoTeleportRules.Apply(data, tileDefinitions, tileCategories, tileRevealMarkers, stagedWorld.MapObjects, ref random);
                BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x4FCA), random);
            }
            else if (index == 26)
            {
                if (!runeBlockedByHelm)
                {
                    uint random = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x4FCA));
                    RandomStep roll = EpisodeTwoRandomRules.Next(random, 2);
                    random = roll.State;
                    PlayerExpiryQueue.InsertEpisodeTwoRuneOfReturn(data, items, (ushort)(roll.Value + 1));
                    BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x4FCA), random);
                    BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x0410), 1);
                }
            }
            else if (index == 9)
            {
                uint random = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x4FCA));
                EpisodeTwoTrapDetectionRules.Apply(data, tileCategories, ref random);
                BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x4FCA), random);
            }
            else if (index == 1)
            {
                var floorContents = new ushort[256];
                foreach (var pair in stagedWorld.MapObjects) floorContents[pair.Key] = Word(pair.Value, 2);
                ObjectDetectionRules.Reveal(data.AsSpan(0x0CF2, 0x3000), world.Width, world.Height, floorContents);
            }
            else if (index == 8)
                detectMonstersNotice = EpisodeTwoItemUseRules.ApplyDetectMonstersSpell(data, items, Word(data, 0x4E0A));
            else if (index == 5)
                shieldApplied = EpisodeTwoItemUseRules.ApplyShieldSpell(data, items, Word(data, 0x4E0A));
            else if (index is >= 18 and <= 22)
                resistanceMessage = EpisodeTwoItemUseRules.ApplyResistanceSpell(data, items, index);
            else if (index == 12)
                EpisodeTwoItemUseRules.ApplyNeutralizePoison(data, items);
            else if (index == 10)
            {
                EpisodeTwoItemKnowledgeRules.Apply(3, data, identifiedItem!);
                resistanceMessage = EpisodeTwoTableItemNameRecovery.ReadName(image, identifiedItem!, data);
            }
            else if (index == 17)
                curseItem![9] |= 7;
            else if (index == 32)
            {
                uint random = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x4FCA));
                CreateTrapPlan plan = EpisodeTwoCreateTrapsRules.Plan(data, world.Width, world.Height,
                    stagedWorld.MapObjects, random);
                int lastHandle = items.NextHandle + (plan.Placements.Length - 1) * 2;
                if (lastHandle > ushort.MaxValue)
                    throw new NotSupportedException("C2 Create Traps logical item handles are exhausted.");
                foreach (CreateTrapPlacement placement in plan.Placements)
                {
                    byte[] record = new byte[8];
                    record[4] = placement.TrapType;
                    ushort handle = items.Allocate(record);
                    ((Dictionary<byte, byte[]>)stagedWorld.MapObjects).Add(placement.ObjectIndex, record);
                    ((Dictionary<byte, ushort>)stagedWorld.ObjectHandles).Add(placement.ObjectIndex, handle);
                    ItemStore.Put(data, 0x4A66 + placement.ObjectIndex * 2, handle);
                    int cell = 0x0CF2 + (placement.Y * 64 + placement.X) * 3;
                    data[cell] = data[cell] == 1 ? (byte)0x22 : (byte)0x3D;
                    data[cell + 1] |= 0x11;
                    data[cell + 2] = placement.ObjectIndex;
                }
                BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x4FCA), plan.Random);
            }
            else
                EpisodeTwoItemUseRules.ApplyLevitationSpell(data, Word(data, 0x4E0A));

            HashSet<ushort> objectHandles = stagedWorld.ObjectHandles.Values.ToHashSet();
            world = stagedWorld with
            {
                Player = stagedWorld.Player with
                {
                    Items = items.Records.Where(pair => !objectHandles.Contains(pair.Key))
                        .ToDictionary(pair => pair.Key, pair => pair.Value)
                }
            };
            return new(ReadState(), overdrawMessages.Concat(index switch
            {
                0 or 14 or 27 or 30 => ["You feel healthier!"],
                4 or 25 => [],
                5 => [shieldApplied ? "You feel protected!" : EpisodeTwoItemUseRules.NoEffectMessage],
                >= 18 and <= 22 => [resistanceMessage ?? throw new InvalidDataException("Missing C2 resistance spell message.")],
                1 => ["You sense objects"],
                8 => detectMonstersNotice ? ["You sense monsters"] : [],
                9 => ["You sense traps"],
                10 => [resistanceMessage ?? throw new InvalidDataException("Missing C2 Identify item name.")],
                17 => [],
                12 => [EpisodeTwoItemUseRules.NeutralizePoisonMessage],
                26 => [runeBlockedByHelm ? EpisodeTwoItemUseRules.RuneOfReturnHelmMessage : EpisodeTwoItemUseRules.RuneOfReturnCastMessage],
                32 => [Word(data, 0x0096) == 2 ? "You feel lucky for some reason!" : "You feel endangered!!"],
                _ => ["You float into the air!"]
            }).ToArray());
        }
    }

    public EpisodeTwoSessionSnapshot AdvanceStory()
    {
        lock (gate)
        {
            RequireNoPendingLevelUpChoice();
            if (storyPage == 0x3a6)
            {
                storyPage = 0;
                storyText = storyTitle = null;
            }
            else if (storyPage == 1)
            {
                storyPage = 0;
                storyText = storyTitle = null;
            }
            else if (storyPage == 2)
            {
                storyText = ReadStoryPage(image, 3);
                storyTitle = null;
                storyPage = 3;
            }
            else if (storyPage == 3)
            {
                storyPage = 0;
                storyText = storyTitle = null;
            }
            else throw new ArgumentException("No Episode Two story page is open.");
            return ReadState();
        }
    }

    public RecoveredSceneGraphics Scene()
    {
        lock (gate) return EpisodeTwoSceneGraphicsRecovery.Read(image, world);
    }

    EpisodeTwoSessionSnapshot ReadState()
    {
        byte[] data = world.Player.Data;
        if (pendingSpecies136MessageData is not null)
        {
            if (ReferenceEquals(pendingSpecies136MessageData, data))
            {
                if (storyPage != 0) throw new InvalidDataException("A C2 species136 message box overlaps another story window.");
                storyPage = 0x3a6;
                storyText = OriginalTextRecovery.Read(image, 0x3a6);
                storyTitle = OriginalTextRecovery.Read(image, 0x3a5);
            }
            pendingSpecies136MessageData = null;
        }
        byte[] Record(ushort handle)
        {
            if (world.Player.Items.TryGetValue(handle, out byte[]? record)) return record;
            foreach (var pair in world.ObjectHandles)
                if (pair.Value == handle && world.MapObjects.TryGetValue(pair.Key, out record)) return record;
            throw new InvalidDataException("Unresolved Episode Two item handle in snapshot.");
        }
        ushort[] Contents(ushort handle)
        {
            byte[] container = Record(handle);
            if (container.Length < 40) throw new InvalidDataException("Invalid Episode Two item container in snapshot.");
            ushort count = ItemStore.Word(container, 36), capacity = ItemStore.Word(container, 38);
            if (count > capacity || container.Length < 40 + capacity * 5)
                throw new InvalidDataException("Invalid Episode Two item container in snapshot.");
            return Enumerable.Range(0, count).Select(index => ItemStore.Word(container, 43 + index * 5)).ToArray();
        }
        string ItemName(ushort handle)
        {
            byte[] item = Record(handle);
            if (item[0] == 1 && item[1] < 43 && (item[9] & 1) == 0 && !EpisodeTwoItemKnowledgeRules.IsKnown(data, 1, item[1]))
                return "A Potion";
            if (EpisodeTwoItemUseRules.IsSpellLearningBook(item) && (item[9] & 1) == 0 && data[0x55C + Word(item, 16) * 12] == 0xFF)
                return "A Book of Spells";
            return item[0] switch
            {
                7 when item[1] == 5 && item[9] == 0 => "Suit of Chain Mail",
                >= 6 and <= 11 => EquipmentNameRecovery.ReadBaseName(image, item),
                3 or 4 when EpisodeTwoTableItemNameRecovery.IsSupported(item, data) => EpisodeTwoTableItemNameRecovery.ReadName(image, item, data),
                1 or 2 or 5 or 13 or 14 or 15 when EpisodeTwoTableItemNameRecovery.IsSupported(item, data) => EpisodeTwoTableItemNameRecovery.ReadName(image, item, data),
                12 or 16 when EpisodeTwoTableItemNameRecovery.IsSupported(item, data) => EpisodeTwoTableItemNameRecovery.ReadName(image, item, data),
                5 or 1 or 2 or 3 or 4 or (>= 12 and <= 16) => throw new NotSupportedException($"C2 item naming for kind {item[0]} is unrecovered."),
                17 or 19 or 20 => EpisodeTwoTableItemNameRecovery.ReadName(image, item, data),
                18 => EpisodeTwoQuantityNameRecovery.ReadBaseName(image, item),
                _ => throw new NotSupportedException($"Item naming is not recovered for kind {item[0]}.")
            };
        }
        ItemStore snapshotItems = new(world, image);
        ushort bag = ItemStore.Word(Record(world.Player.PlayerHandle), 43 + 13 * 5);
        ushort freeHand = ItemStore.Word(Record(world.Player.PlayerHandle), 43 + 7 * 5);
        ItemView? freeHandItem = freeHand == 0 ? null : new ItemView(freeHand, ItemName(freeHand), 0);
        ItemView[] inventory = bag == 0 ? [] : Contents(bag).Select(handle =>
        {
            ushort[] equipmentSlots = EquipmentTargetSlots(snapshotItems, handle);
            return new ItemView(handle, ItemName(handle), 0, CanEquip: equipmentSlots.Length != 0,
                CanUse: EpisodeTwoItemUseRules.IsSupported(Record(handle)), EquipmentSlots: equipmentSlots);
        }).ToArray();
        GearView[] equipment = GearSlots.Select(entry =>
        {
            ushort handle = snapshotItems.PlayerSlot(entry.Slot);
            byte[]? item = handle == 0 ? null : snapshotItems.Record(handle);
            return new GearView(entry.Slot, entry.Label, handle, item is null ? "Empty" : ItemName(handle),
                item is not null && (item[9] & 6) != 4 && CanEquipmentAction(data) && CanApplyEquipmentEffects(data, entry.Slot, item, false, snapshotItems));
        }).ToArray();
        int cell = 0x0CF2 + (data[0x4E22] * 64 + data[0x4E23]) * 3;
        byte objectIndex = data[cell + 2];
        ushort floor = objectIndex == 0 ? (ushort)0 : ItemStore.Word(world.MapObjects[objectIndex], 2);
        ItemView[] ground = floor == 0 ? [] : Contents(floor).Select(handle => new ItemView(handle, ItemName(handle), 0)).ToArray();
        ushort[] identifyHandles = IdentifyHandles(snapshotItems, data);
        ItemView[] identifyTargets = identifyHandles.Select(handle => new ItemView(handle, ItemName(handle), 0)).ToArray();
        ItemView[] curseTargets = RemoveCurseHandles(snapshotItems)
            .Where(handle => IsRemoveCurseTarget(Record(handle)))
            .Select(handle => new ItemView(handle, ItemName(handle), 0)).ToArray();
        EpisodeTwoSpellView[] spells = Enumerable.Range(0, 36)
            .Where(index => data[0x55C + index * 12] != 0xFF && (data[0x55C + index * 12] != 0xFE || index is 21 or 22))
            .Select(index => new EpisodeTwoSpellView(index, EpisodeTwoTableItemNameRecovery.ReadSpellName(image, index),
                unchecked((sbyte)data[0x55C + index * 12]), index == 0 && data[0x55C] == 1 && Word(data, 0x55E) == 50 ||
                    index == 5 && data[0x55C + index * 12] == 1 && Word(data, 0x55E + index * 12) == 50 ||
                    index == 11 && unchecked((sbyte)data[0x55C + index * 12]) > 0 && Word(data, 0x55E + index * 12) == 50 &&
                    Word(data, 0x4A34) == 0 && data.AsSpan(0x4F1E, 10).IndexOfAnyExcept((byte)0) < 0 ||
                    index == 12 && data[0x55C + index * 12] == 4 && Word(data, 0x55E + index * 12) == 50 ||
                    index == 9 && data[0x55C + index * 12] == 3 && Word(data, 0x55E + index * 12) == 300 ||
                    index == 1 && data[0x55C + index * 12] == 1 && Word(data, 0x55E + index * 12) == 300 ||
                    (index is 3 or 7 or 15 or 16) && data[0x55C + index * 12] == (index == 3 ? 1 : index == 7 ? 3 : 4) && Word(data, 0x55E + index * 12) == 50 ||
                    index == 13 && data[0x55C + index * 12] == 6 && Word(data, 0x55E + index * 12) == 50 ||
                    index == 28 && data[0x55C + index * 12] == 7 && Word(data, 0x55E + index * 12) == 50 ||
                    index == 29 && data[0x55C + index * 12] == 6 && Word(data, 0x55E + index * 12) == 50 ||
                    (index is 31 or 33 or 34 or 35) && data[0x55C + index * 12] == 9 && Word(data, 0x55E + index * 12) == 50 ||
                    index is 23 or 24 && data[0x55C + index * 12] == 6 && Word(data, 0x55E + index * 12) == 50 ||
                    index == 8 && data[0x55C + index * 12] == 3 && Word(data, 0x55E + index * 12) == 300 ||
                    index is >= 18 and <= 22 && unchecked((sbyte)data[0x55C + index * 12]) == (index >= 21 ? -2 : 4) && Word(data, 0x55E + index * 12) == 50 &&
                    ResistanceSpellStateSupported(data, index) ||
                    index is 4 or 14 && unchecked((sbyte)data[0x55C + index * 12]) > 0 && Word(data, 0x55E + index * 12) == 50 ||
                    index == 25 && data[0x55C + index * 12] == 4 && Word(data, 0x55E + index * 12) == 50 ||
                    index == 26 && data[0x55C + index * 12] == 4 && Word(data, 0x55E + index * 12) == 50 &&
                    Word(data, 0x0096) <= 2 && Word(data, 0x4F1E) == 0 && Word(data, 0x4DEC) == 0 ||
                    index == 27 && data[0x55C + index * 12] == 7 && Word(data, 0x55E + index * 12) == 50 ||
                    index == 30 && data[0x55C + index * 12] == 9 && Word(data, 0x55E + index * 12) == 50 &&
                    SignedWord(data, 0x4E02) >= 0 &&
                    SignedWord(data, 0x4E04) > 0 && SignedWord(data, 0x4E02) <= SignedWord(data, 0x4E04) && Word(data, 0x4E2E) == 0 ||
                    index == 32 && data[0x55C + index * 12] == 9 && Word(data, 0x55E + index * 12) == 50 &&
                    (Word(data, 0x3D96 + Word(data, 0x0096) * 0x24) == 2 ||
                     Word(data, 0x0096) == 2 && Word(data, 0x3D96 + 2 * 0x24) == 3 && Word(data, 0x3D96 + 2 * 0x24 + 2) == 0) ||
                    index == 17 && data[0x55C + index * 12] == 4 && Word(data, 0x55E + index * 12) == 600 &&
                    curseTargets.Length != 0 ||
                    index == 10 && data[0x55C + index * 12] == 3 && Word(data, 0x55E + index * 12) == 600 &&
                    identifyHandles.Length != 0)).ToArray();
        short health = SignedWord(data, 0x4E02), maximumHealth = SignedWord(data, 0x4E04);
        spells = spells.Select(spell => spell with
        {
            CanCast = spell.CanCast && (spell.Index is not (0 or 14 or 27 or 30) ||
                    health >= 0 && maximumHealth > 0 && health <= maximumHealth && Word(data, 0x4E2E) == 0)
        }).ToArray();
        string? deathReason = data[0x4FCE] == 4
            ? Encoding.Latin1.GetString(data.AsSpan(0x4E94, 80)).Split('\0')[0]
            : null;
        EpisodeTwoLevelUpChoiceView[] levelUpChoices = pendingLevelUpMelee?.Progress.Choices
            .Select(index => new EpisodeTwoLevelUpChoiceView(index, EpisodeTwoTableItemNameRecovery.ReadSpellName(image, index)))
            .ToArray() ?? [];
        return new(Word(data, 0x0096), data[0x4E23], data[0x4E22], SignedWord(data, 0x4E02),
            SignedWord(data, 0x4E04), SignedWord(data, 0x4E06), SignedWord(data, 0x4E08),
            BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x3D0A)), data.AsSpan(0x4DEE, 8).ToArray(),
            world.Width, world.Height, world.Player.PlayerHandle, data.AsSpan(0x0CF2, 0x3000).ToArray(),
            world.MapObjects.OrderBy(item => item.Key).Select(item => new EpisodeTwoObjectSnapshot(item.Key, item.Value.ToArray())).ToArray(),
            inventory, ground, spells, storyPage == 0 ? null : new(storyPage, storyText!, storyPage == 2, storyTitle), deathReason,
            identifyTargets, curseTargets, pendingLightTarget ? "light" : pendingMagicArrowTarget ? Word(data, 0x074E) switch
            {
                7 => "cold-bolt", 13 => "cold-ball", 15 => "fire-bolt", 16 => "lightning-bolt", 23 => "sleep-monster", 24 => "slow-monster", 28 => "fireball", 29 => "ball-lightning", 31 => "transmogrify-monster", 33 => "haste-monster", 34 => "teleport-away", 35 => "clone-monster", _ => "magic-arrow"
            } : pendingClairvoyanceSpellTarget ? "clairvoyance-spell" : pendingClairvoyanceTarget ? "clairvoyance" : null,
            freeHandItem, equipment, levelUpChoices);
    }

    ushort[] EquipmentTargetSlots(ItemStore items, ushort handle)
    {
        if (!CanEquipmentAction(world.Player.Data)) return [];
        try
        {
            byte[] item = items.Record(handle);
            ushort[] candidates = EquipmentSlots(item[0]);
            return candidates.Where(slot => items.PlayerSlot(slot) == 0 &&
                CanApplyEquipmentEffects(world.Player.Data, slot, item, true, items)).ToArray();
        }
        catch (NotSupportedException) { return []; }
    }

    bool CanEquipmentAction(ReadOnlySpan<byte> data)
    {
        try { RequireEquipmentAction(data.ToArray(), new ItemStore(world, image)); }
        catch (NotSupportedException) { return false; }
        return true;
    }

    static ushort[] IdentifyHandles(ItemStore items, ReadOnlySpan<byte> data)
    {
        var result = new List<ushort>();
        byte[] currentData = data.ToArray();
        foreach (ushort handle in CarriedHandles(items))
        {
            byte[] item = items.Record(handle);
            if (item.Length < 10) throw new InvalidDataException("Truncated C2 carried item record.");
            // Packs and purses are known by category and are never offered as identification targets.
            if (item[0] is 16) continue;
            if ((item[8] & 0x20) == 0 && (item[9] & 1) == 0)
            {
                byte[] identified = item.ToArray();
                EpisodeTwoItemKnowledgeRules.Apply(3, currentData, identified);
                if (EpisodeTwoTableItemNameRecovery.IsSupported(identified, currentData)) result.Add(handle);
            }
        }
        return result.ToArray();
    }

    static byte[] FindIdentifyTarget(ItemStore items, ReadOnlySpan<byte> data, ushort handle)
    {
        if (!IdentifyHandles(items, data).Contains(handle))
            throw new ArgumentException("Choose an unidentified carried item with a recovered name.");
        return items.Record(handle);
    }

    static ushort[] RemoveCurseHandles(ItemStore items)
        => CarriedHandles(items);

    static bool Carries(ItemStore items, byte kind, byte subtype)
    {
        var pending = new Stack<ushort>();
        var visited = new HashSet<ushort>();
        for (int slot = 0; slot < 15; slot++) pending.Push(items.PlayerSlot(slot));
        while (pending.TryPop(out ushort handle))
        {
            if (handle == 0 || !visited.Add(handle)) continue;
            byte[] item = items.Record(handle);
            if (item.Length < 10) throw new InvalidDataException("Truncated C2 carried item record.");
            if (item[0] == kind && item[1] == subtype) return true;
            if ((item[9] & 128) != 0)
                foreach (ushort child in items.Contents(handle)) pending.Push(child);
        }
        return false;
    }

    static ushort[] CarriedHandles(ItemStore items)
    {
        var result = new List<ushort>();
        var visited = new HashSet<ushort>();
        void Add(ushort handle)
        {
            if (handle != 0 && visited.Add(handle)) result.Add(handle);
        }
        for (int slot = 0; slot < 15; slot++)
        {
            ushort handle = items.PlayerSlot(slot);
            Add(handle);
            if (handle == 0 || slot is not (4 or 13)) continue;
            byte[] item = items.Record(handle);
            if (item.Length < 10) throw new InvalidDataException("Truncated C2 carried item record.");
            byte expectedKind = slot == 4 ? (byte)15 : (byte)16;
            if (item[0] == expectedKind && (item[9] & 128) != 0)
                foreach (ushort child in items.Contents(handle)) Add(child);
        }
        return result.ToArray();
    }

    static bool IsRemoveCurseTarget(ReadOnlySpan<byte> item) => item.Length > 9 &&
        (item[9] & 6) == 4 && (item[9] & 1) != 0;

    static byte[] FindRemoveCurseTarget(ItemStore items, ushort handle)
    {
        if (!RemoveCurseHandles(items).Contains(handle) || !IsRemoveCurseTarget(items.Record(handle)))
            throw new ArgumentException("Choose an identified cursed item from carried inventory.");
        return items.Record(handle);
    }

    bool IsKeepStoryTarget(byte[] data, ushort action)
    {
        if (action != 8 || data[0x4E23] != 28 || data[0x4E22] != 23) return false;
        const int cell = 0x0CF2 + (22 * 64 + 27) * 3;
        return data[cell] == 0x6c && data[cell + 1] == 7 && data[cell + 2] == 31 &&
            world.MapObjects.TryGetValue(31, out byte[]? obj) && obj.AsSpan().SequenceEqual(new byte[] { 0, 0, 0, 0, 0, 0x60, 0, 0 }) &&
            Word(data, 0x4A66 + 31 * 2) == world.ObjectHandles[31];
    }

    static bool IsLevelTwoShadeStoryTarget(RecoveredEpisodeTwoStartWorld world, ushort action)
    {
        byte[] data = world.Player.Data;
        const int eventCell = 0x0cf2 + (5 * 64 + 3) * 3;
        int linkCell = 0x0cf2 + (14 * 64 + 9) * 3;
        byte index = data[eventCell + 2];
        Span<byte> activeMap = stackalloc byte[25 * 25 * 3];
        int offset = 0;
        for (int y = 0; y < 25; y++)
        for (int x = 0; x < 25; x++)
        {
            int cell = 0x0cf2 + (y * 64 + x) * 3;
            activeMap[offset++] = data[cell];
            activeMap[offset++] = data[cell + 1];
            activeMap[offset++] = 0;
        }
        return action == 7 && Word(data, 0x0096) == 2 && data[0x4e23] == 4 && data[0x4e22] == 5 &&
            Word(data, 0x0388) == 25 && Word(data, 0x038a) == 25 && data[0x4e37] == 0 &&
            Convert.ToHexStringLower(SHA256.HashData(activeMap)) ==
                "94e7656fd65afc4de20fd0add8d5f455b9bda1d7f33924b640356d43cb66dd20" &&
            data[eventCell] == 0x0b && data[eventCell + 1] == 0x27 && index != 0 &&
            data.AsSpan(linkCell, 3).SequenceEqual(new byte[] { 0x14, 0, 0 }) &&
            world.ObjectHandles.TryGetValue(index, out ushort handle) && Word(data, 0x4a66 + index * 2) == handle &&
            world.MapObjects.TryGetValue(index, out byte[]? record) &&
            record.AsSpan().SequenceEqual(new byte[] { 0, 0, 0, 0, 0, 0x54, 0, 0 });
    }

    static bool IsLevelTwoShadeStoryReturnTarget(RecoveredEpisodeTwoStartWorld world, ushort action)
    {
        byte[] data = world.Player.Data;
        if (action == 1)
        {
            const int linkCell = 0x0cf2 + (14 * 64 + 9) * 3;
            const int sourceCell = 0x0cf2 + (15 * 64 + 9) * 3;
            return Word(data, 0x0096) == 2 && data[0x4e23] == 9 && data[0x4e22] == 15 && data[0x4e37] == 1 &&
                Word(data, 0x0388) == 25 && Word(data, 0x038a) == 25 &&
                data.AsSpan(sourceCell, 3).SequenceEqual(new byte[] { 1, 2, 0 }) &&
                data.AsSpan(linkCell, 3).SequenceEqual(new byte[] { 0x13, 2, 0 });
        }
        int x = data[0x4e23], cell = 0x0cf2 + (5 * 64 + x) * 3;
        if (action != 3 || Word(data, 0x0096) != 2 || data[0x4e22] != 5 || x is < 3 or > 11 ||
            Word(data, 0x0388) != 25 || Word(data, 0x038a) != 25 || data[0x4e37] != 1) return false;
        if (x == 11) return data.AsSpan(cell, 3).SequenceEqual(new byte[] { 1, 2, 0 });
        if (x != 3) return data.AsSpan(cell, 3).SequenceEqual(new byte[] { 0x0b, 0x26, 0 });
        byte index = data[cell + 2];
        return data[cell] == 0x0b && data[cell + 1] == 0x27 && index != 0 &&
            world.ObjectHandles.TryGetValue(index, out ushort handle) && Word(data, 0x4a66 + index * 2) == handle &&
            world.MapObjects.TryGetValue(index, out byte[]? record) &&
            record.AsSpan().SequenceEqual(new byte[] { 0, 0, 0, 0, 0, 0x58, 0, 0 });
    }

    static bool IsLevelTwoShadeApproachTarget(RecoveredEpisodeTwoStartWorld world, ushort action)
    {
        byte[] data = world.Player.Data;
        const int cell = 0x0cf2 + (5 * 64 + 10) * 3;
        byte index = data[cell + 2];
        return action == 7 && Word(data, 0x0096) == 2 && data[0x4e23] == 11 && data[0x4e22] == 5 &&
            Word(data, 0x0388) == 25 && Word(data, 0x038a) == 25 && data[cell] == 0x0b && data[cell + 1] == 0x2f &&
            index != 0 && world.ObjectHandles.TryGetValue(index, out ushort handle) && Word(data, 0x4a66 + index * 2) == handle &&
            world.MapObjects.TryGetValue(index, out byte[]? record) &&
            record.AsSpan().SequenceEqual(new byte[] { 0, 0, 0, 0, 0, 0x48, 0x75, 0x03 });
    }

    string RunLevelTwoShadeApproachEvent()
    {
        byte[] data = world.Player.Data;
        const int cell = 0x0cf2 + (5 * 64 + 10) * 3;
        byte index = data[cell + 2];
        var mapObjects = world.MapObjects.ToDictionary();
        var objectHandles = world.ObjectHandles.ToDictionary();
        var heap = world.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
        byte[] record = mapObjects[index];
        ushort handle = world.ObjectHandles[index];
        for (int y = 1; y <= 9; y++)
        for (int x = 1; x <= 11; x++)
        {
            int visibleCell = 0x0cf2 + (y * 64 + x) * 3;
            data[visibleCell + 1] = (byte)((data[visibleCell + 1] & 0xf7) | 2);
        }
        record[5] &= 3;
        ItemStore.Put(record, 6, 0);
        data[cell + 1] &= 0xfe;
        if (!new MapObjectRecord(ItemStore.Word(record, 0), ItemStore.Word(record, 2), record[4], record[5],
                ItemStore.Word(record, 6)).IsDiscardable)
            throw new InvalidDataException("The captured C2 shade event did not become a discardable map object.");
        mapObjects.Remove(index);
        objectHandles.Remove(index);
        ItemStore.Put(data, 0x4a66 + index * 2, (ushort)0);
        data[cell + 2] = 0;
        record.AsSpan().Clear();
        heap[handle] = record;
        if (ItemStore.Word(data, 0x4a66) == 0) ItemStore.Put(data, 0x4a66, handle);
        world = world with
        {
            Player = world.Player with { Items = heap },
            MapObjects = mapObjects,
            ObjectHandles = objectHandles
        };
        return OriginalTextRecovery.Read(image, 0x375);
    }

    static bool HasFreshKeepStoryState(ReadOnlySpan<byte> data) =>
        data[0x4E36] == 0 && AllZero(data.Slice(0x4000, 4)) && AllZero(data.Slice(0x3F28, 4)) &&
        AllZero(data.Slice(0x4E43, 0x0B));

    static bool IsLevelTwoArchwayEntry(ReadOnlySpan<byte> data, ushort action, bool importedPartOne, bool returnedReentry = false)
    {
        if (action != 1 || Word(data, 0x0096) != 2 || data[0x4E23] != 12 || data[0x4E22] != 24) return false;
        int cell = 0x0CF2 + (23 * 64 + 12) * 3;
        return data[cell] == 0x61 && data[cell + 1] == 7 &&
            (data[cell + 2] == 37 || importedPartOne && data[0x4FCE] == 1 && data[cell + 2] == 2 || returnedReentry && data[cell + 2] == 48);
    }

    static bool IsLevelTwoArchwayReturn(ReadOnlySpan<byte> data, ushort action)
    {
        if (action != 5 || Word(data, 0x0096) != 2 || data[0x4E23] != 12 || data[0x4E22] != 22) return false;
        int cell = 0x0CF2 + (23 * 64 + 12) * 3;
        return data[cell] == 0x61 && data[cell + 1] == 7 && data[cell + 2] == 37;
    }

    static bool AllZero(ReadOnlySpan<byte> bytes) => bytes.IndexOfAnyExcept((byte)0) < 0;

    RecoveredEpisodeTwoStartWorld CreateCapturedOgreClone(NeImage image, RecoveredEpisodeTwoStartWorld world,
        ItemStore items, byte[] source, ref uint random)
    {
        byte[] data = world.Player.Data;
        (int X, int Y)[] directions = [(0, -1), (1, -1), (1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1)];
        (int X, int Y)? destination = null;
        foreach ((int dx, int dy) in directions)
        {
            int x = source[23] + dx, y = source[22] + dy;
            if ((uint)x >= world.Width || (uint)y >= world.Height || (x == data[0x4E23] && y == data[0x4E22])) continue;
            int cell = 0x0CF2 + (y * 64 + x) * 3;
            byte objectIndex = data[cell + 2];
            if (!TerrainRules.CanEnter(2, data[cell], tileDefinitions[data[cell]], tileCategories[data[cell]], objectIndex)) continue;
            if (objectIndex != 0 && (!world.MapObjects.TryGetValue(objectIndex, out byte[]? mapObject) || ItemStore.Word(mapObject, 0) != 0)) continue;
            destination = (x, y); break;
        }
        if (destination is null) throw new NotSupportedException("C2 Clone Monster has no recovered adjacent clone destination.");

        byte[] templates = image.Data(image.Segments[16]);
        int templateOffset = ItemStore.Word(templates, 0x11b8 + source[1] * 2);
        if (templateOffset == 0 || templateOffset + 34 > templates.Length || templates[templateOffset + 1] != source[1])
            throw new NotSupportedException("C2 Clone Monster Huge Ogre template is not recovered.");
        int templateLength = 34 + templates[templateOffset + 18] * 4;
        if (templateOffset + templateLength > templates.Length) throw new InvalidDataException("C2 creature template is truncated.");
        byte[] itemDefinitions = image.Data(image.Segments[11]);
        ushort actor = EntityCreationRules.Create(templates.AsSpan(templateOffset, templateLength), 0,
            Word(data, 0x3D98 + 2 * 0x24), Word(data, 0x4C60), Word(data, 0x00A8),
            BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x3D0A)), itemDefinitions, ref random,
            items.Allocate, items.CreateContainer, (container, child) => items.Append(container, child, false), items.Free,
            randomStep: EpisodeTwoRandomRules.Next,
            createCurrencyItem: (int denomination, ushort level, ref uint state) =>
                EpisodeTwoCurrencyFactoryRules.Create(denomination, level, data, itemDefinitions, ref state));
        if (actor == 0) throw new NotSupportedException("C2 Clone Monster creature allocation failed.");

        byte[] clone = items.Record(actor);
        clone[10] |= 1;
        clone[21] = 0xff; clone[22] = checked((byte)destination.Value.Y); clone[23] = checked((byte)destination.Value.X);
        clone[24] = data[0x4E22]; clone[25] = data[0x4E23];
        BinaryPrimitives.WriteUInt32LittleEndian(clone.AsSpan(14), 0x6a1);
        var occupied = new bool[256];
        foreach (byte index in world.MapObjects.Keys) occupied[index] = true;
        byte cloneObject = MapObjectAllocation.FindFreeSlot(occupied);
        byte[] mapObjectRecord = new byte[8];
        ushort mapObjectHandle = items.Allocate(mapObjectRecord);
        ItemStore.Put(mapObjectRecord, 0, actor);
        ((Dictionary<byte, byte[]>)world.MapObjects).Add(cloneObject, mapObjectRecord);
        ((Dictionary<byte, ushort>)world.ObjectHandles).Add(cloneObject, mapObjectHandle);
        ItemStore.Put(data, 0x4A66 + cloneObject * 2, mapObjectHandle);
        data[0x0CF2 + (destination.Value.Y * 64 + destination.Value.X) * 3 + 2] = cloneObject;
        items.RegisterEntity(actor);
        HashSet<ushort> objectHandles = world.ObjectHandles.Values.ToHashSet();
        return world with { Player = world.Player with { Items = items.Records.Where(pair => !objectHandles.Contains(pair.Key)).ToDictionary(pair => pair.Key, pair => pair.Value) } };
    }

    static RecoveredEpisodeTwoStartWorld CreateTransmogrifiedActor(NeImage image, RecoveredEpisodeTwoStartWorld world,
        ItemStore items, byte[] oldActor, byte objectIndex, ref uint random)
    {
        byte[] data = world.Player.Data;
        byte[] definitions = image.Data(image.Segments[16]);
        ushort depth = Word(data, 0x3D98 + 2 * 0x24);
        (ushort species, ushort group) = EpisodeTwoTransmogrifyRules.Select(definitions, depth, ref random);
        (int finalX, int finalY, uint finalClock) = species switch
        {
            12 => (2, 13, 0x698u),
            29 => (3, 13, 0x6ACu),
            30 => (2, 13, 0x68Cu),
            93 => (3, 13, 0x68Cu),
            94 => (2, 13, 0x68Cu),
            _ => throw new NotSupportedException("C2 Transmogrify selected an uncaptured replacement species.")
        };
        int oldCell = 0x0CF2 + (13 * 64 + 1) * 3;
        int finalCell = 0x0CF2 + (finalY * 64 + finalX) * 3;
        if (data[finalCell + 2] != 0) throw new NotSupportedException("C2 Transmogrify destination cell is occupied.");
        int templateOffset = ItemStore.Word(definitions, 0x11B8 + species * 2);
        if (templateOffset == 0 || templateOffset + 34 > definitions.Length || definitions[templateOffset + 1] != species)
            throw new NotSupportedException("C2 Transmogrify replacement template is not recovered.");
        int templateLength = 34 + definitions[templateOffset + 18] * 4;
        if (templateOffset + templateLength > definitions.Length) throw new InvalidDataException("C2 Transmogrify template is truncated.");
        byte[] itemDefinitions = image.Data(image.Segments[11]);
        ushort actor = EntityCreationRules.Create(definitions.AsSpan(templateOffset, templateLength), group,
            Word(data, 0x3D98 + 2 * 0x24), Word(data, 0x4C60), Word(data, 0x00A8),
            BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x3D0A)), itemDefinitions, ref random,
            items.Allocate, items.CreateContainer, (container, child) => items.Append(container, child, false), items.Free,
            randomStep: EpisodeTwoRandomRules.Next,
            createCurrencyItem: (int denomination, ushort level, ref uint state) =>
                EpisodeTwoCurrencyFactoryRules.Create(denomination, level, data, itemDefinitions, ref state));
        if (actor == 0) throw new NotSupportedException("C2 Transmogrify replacement allocation failed.");

        byte[] replacement = items.Record(actor);
        ItemStore.Put(replacement, 2, EpisodeTwoTransmogrifyRules.PreserveHealth(Word(oldActor, 2), Word(oldActor, 4), Word(replacement, 4)));
        replacement[10] = (byte)((replacement[10] | 0x85) & 0xF7);
        replacement[22] = 13; replacement[23] = 1;
        replacement[24] = data[0x4E22]; replacement[25] = data[0x4E23];
        replacement[26] = 0;

        ushort mapHandle = world.ObjectHandles[objectIndex];
        if (!world.MapObjects.TryGetValue(objectIndex, out byte[]? mapObject)) throw new InvalidDataException("C2 Transmogrify map object is missing.");
        ItemStore.Put(mapObject, 0, actor);
        ItemStore.Put(items.Record(mapHandle), 0, actor);

        items.RegisterEntity(actor);
        ushort oldHandle = ItemStore.Word(oldActor, 28);
        ushort oldInventory = ItemStore.Word(oldActor, 8);
        if (oldInventory != 0) items.FreeInventory(oldInventory);
        RemoveScheduledActor(items, data, oldHandle);
        items.Free(oldHandle);

        data[oldCell + 2] = 0;
        data[finalCell + 2] = objectIndex;
        replacement[21] = 2;
        replacement[22] = checked((byte)finalY); replacement[23] = checked((byte)finalX);
        BinaryPrimitives.WriteUInt32LittleEndian(replacement.AsSpan(14), finalClock);
        HashSet<ushort> objectHandles = world.ObjectHandles.Values.ToHashSet();
        return world with
        {
            Player = world.Player with
            {
                Items = items.Records.Where(pair => !objectHandles.Contains(pair.Key))
                    .ToDictionary(pair => pair.Key, pair => pair.Value)
            }
        };
    }

    static void RemoveScheduledActor(ItemStore items, byte[] data, ushort actor)
    {
        ushort listHandle = Word(data, 0x4FD2);
        byte[] list = items.Record(listHandle);
        int count = Word(list, 0);
        for (int index = 0; index < count; index++)
        {
            if (Word(list, 4 + index * 2) != actor) continue;
            list.AsSpan(6 + index * 2, (count - index - 1) * 2).CopyTo(list.AsSpan(4 + index * 2));
            ItemStore.Put(list, 0, (ushort)(count - 1));
            return;
        }
        throw new InvalidDataException("C2 Transmogrify old actor is absent from the scheduler list.");
    }

    static RecoveredEpisodeTwoStartWorld CloneWorld(RecoveredEpisodeTwoStartWorld source) => source with
    {
        Player = source.Player with
        {
            Data = source.Player.Data.ToArray(),
            Items = source.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray())
        },
        MapObjects = source.MapObjects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
        ObjectHandles = source.ObjectHandles.ToDictionary(pair => pair.Key, pair => pair.Value)
    };

    static string HashWorldHeap(RecoveredEpisodeTwoStartWorld world)
    {
        var records = world.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach ((byte index, ushort handle) in world.ObjectHandles) records[handle] = world.MapObjects[index];
        using IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> header = stackalloc byte[4];
        foreach ((ushort handle, byte[] record) in records.OrderBy(pair => pair.Key))
        {
            BinaryPrimitives.WriteUInt16LittleEndian(header, handle);
            BinaryPrimitives.WriteUInt16LittleEndian(header[2..], checked((ushort)record.Length));
            hash.AppendData(header);
            hash.AppendData(record);
        }
        return Convert.ToHexStringLower(hash.GetHashAndReset());
    }

    static bool IsCapturedLevelTwentyEighthFrontier(string dataHash, string heapHash) =>
        (dataHash, heapHash) is
            ("30c8e5b4b1f0462bb3563d8667bd7e713f440d9d7d7b498c14e90d9dc80ba889", "c1ccca72b4b720eb8826375b6244ceffc9e907df595f44846632b9eb1180a3bf") or
            ("6bc2b39d13e456344c972eb795cf4ee34efc1d7c452b079e103fa62d788d07d0", "007591976226e9170c43e2f7a71e1ebcae9e9d9a7e254de9f37a17743ac6c1ed") or
            ("41601403d393f7718463a3b1f195ed0eb6e1f2972e025fbdd233e4a873b4324d", "c1ccca72b4b720eb8826375b6244ceffc9e907df595f44846632b9eb1180a3bf") or
            ("da0678efaabd9cd997416aeacf8e67bd00b213b94746f497a842980b8de7f89a", "17fcd8fbbe2c1927adf7e0ec40791e9f996e3a61a6049d511c7786967e145e79") or
            ("a9fdf56943ab82a583b4125bb6b0f25c4a24cb593722f173ea983c79b06c1286", "7023f0060eb97232727b606d6ecd73b2c4ef58f3416f6a91622bcaf5d15a0f78") or
            ("cdabecce1487d831ab781092084f1286ad2eb13c25442ef98db2b15e02ef1231", "b6afe98290d01df1a243a2e796800b4ee5bb321a3e4e62afa3163bc55871cc87") or
            ("5be6c287ca055ddea5a0159e4425307edac1eccf0e5bb0f86fbb94351822224e", "eaa2dcce3f0a5442c196569bb620fba450f1a7714677c908ab4c627c68223505") or
            ("9e261b29e7a34342388a11fd133d88c322f1f1aa9eed6bc5c852190acc6bdeae", "da89daaf8935ed887c7194df843d41c3c05807422f55d3b718dfa2c7483114d9") or
            ("9b586911ecd3bae7267f3410237e769d41a9a2747c24d99f6c530f7421dc8ce7", "e488b9f92559cf9d97645f88e14dcdddc7c761f46d27c1534706903b0f605bff") or
            ("787d8d7aa10e8a99b14109e8005a54a59b96d9a07a31f81ab10157251e7c6c55", "bae1696a4b2e0be7e17fb2154cbdf580118008d9b82b4d46a312fea479de304c") or
            ("5be6c287ca055ddea5a0159e4425307edac1eccf0e5bb0f86fbb94351822224e", "eaa2dcce3f0a5442c196569bb620fba450f1a7714677c908ab4c627c68223505") or
            ("36d697d5f905027b0ccdb87a3793025ac123a16fa1fa15f891f906f1d5029f9f", "da89daaf8935ed887c7194df843d41c3c05807422f55d3b718dfa2c7483114d9") or
            ("b75897c141bb7c0e0bedaba7c6bfde58aaab9074ab7a34999aca86475a726d1e", "e488b9f92559cf9d97645f88e14dcdddc7c761f46d27c1534706903b0f605bff") or
            ("782996a0b574c36da768ee7cb393237d5346fd94f8a25c53dbd5c1c3a20fcaaa", "162b1acc9c4802343ce491248bcd86c5a1ab41dae15073f01a476846f6c117a0") or
            ("854b4f455c6e5f87f531c1b39dabc756a982a5c75c452ac0433829b4e2e82259", "5d8603b68ff7322382b42420af05d6d0dadec03a868f8e80a7f6b93828bdd43a") or
            ("216fd71197f00e3291bf73bef869331d9b5d5b2850232b3dba20ef5b32328844", "b942fd5690a1f72d4580097ee40f8efe200398cdfe090851f7de92e26a8efa2e") or
            ("d1a6652b345fe1b8be1aaa53278ef5eb57ddf24e72bc39f18046c49f5aad4319", "61a5e33c982d4278c4c3190e39d91ae121afd0f2e2f7c9b3875ff96137c05236") or
            ("6f3fe454f1c5ca2599ce53fb3ef18c0a44f3db01e655188e6ba70e7b7449f27c", "daa29cf4f7a6cae0480fb57b6ff686e0fdfe289d39775f46e668589a368dc228") or
            ("e596e6c628063666787cbe1c66fa5b87fcc73136bbbbcf68dbe4bf4668cba3a9", "b4d39f18892d91a344b5616dcb34236fae86476dbd33bf817edae09640a6f7ec") or
            ("c13c5a399511d00062cdc1aca9b6fb21189b1e6b57086195a77ecc3234d6aab9", "049b78b74fac8419e6c81c0d42ba853d294c812ad017e898c734634423f30514") or
            ("bb4baf3c6a713a827f8e57f2e3f0d67fa35dc21ac097f40274eff561628b8001", "9f3d7fc0848bd6c16b9e9893588baf64d437a280fcbbf53aab6218d02585b987");

    static bool IsCapturedLevelTwentyTenthFrontier(string dataHash, string heapHash) =>
        (dataHash, heapHash) is
            ("003f35aa604fded7d0cfd795fced521bc227f4dd010900e30293111044e17a6e", "9553cb19a24ddf7eeb59a0081f5c82b49a9ed66a0d60aa4a608be9f5b77fbea5") or
            ("0536aee53e37c6972dc396717c835e892baeb787b676a6ff6a557c9d3828473f", "931dc96be8050cf42395f82ae96d36264c655bcce2d968135a919c49b447b165") or
            ("0a1377550eecd6977c1be987edb62b2c51d975cb897e6eed086fa180220d2282", "6d07fa116c30024eee2e1e7cb41fd1bdff8c60ab115d292850dab87f8fadd927") or
            ("0d4251e74e81a9d5d8df24d1273334c5e6453bc358b4d1edcca3e001314e1db0", "f8e47f54fb71024dc704ddd205e7b0bc32ac6233f24e4bb134e817262e71a9f9") or
            ("0f557e416bb48cf63b864aa1b522d919f26def7cbd222f96c5889c4d663e0193", "5fe19c4cd7497629c9031eeb01518f572df7781e9e4c5e66413e6ab257aaafad") or
            ("12ad6d75878ce58fd4cae4ab31b795667de3a7edac9c78c96fe40bf5cf99c3af", "d96abbee94b89b573fa34a50de25b7ca1016cb3b14478209985207b6984e5f78") or
            ("12cd4dcfc57f675798c164a2e22ede7e8b4b7f285a61aad95866ca2b1cb55da5", "e6e2d2daf8e8c488b06a58fffe14e93a4bbd7503ff10195ff2a5e30eb0fc07c2") or
            ("149fdae55fd82a950b5f6674d4f6b4bb84f00e9b588f5f333a7d0a5cd99a73a4", "da2d6cb21b60e51c8116b14e12c5c374430d18092aec96ac27c4877f38d1b0a5") or
            ("19d3284bafd589a1ffe0d9aa190c4435995a1aba61cdfacdf0f9fd3f9f8cff21", "579f0be12784d9d9c43bfd8e99f754f55030061390e964313bf4e7db7a82ff4a") or
            ("1f93d6560d6249601642b695ea12e22303f817dafb1929e68ab9c414e1a04210", "29bf2338a35ec0df7bfebfa00e1142f87936e1061d45e599174f7225c921df60") or
            ("22edf683bb047928f6a60e29d8d1e529bf57d1848e59fd7068bee283293f1882", "da2d6cb21b60e51c8116b14e12c5c374430d18092aec96ac27c4877f38d1b0a5") or
            ("241d94fe8fcd95ac21ae05b3e40ab790520c10f3c9722ca481264e0a9cee7571", "1457aa559eb14fb5171dbef7c22422aefff0cb4f6114bdcbdd90a200935b3de8") or
            ("248e85ecc3578fe69b410d781b6c09f2dbd9c0893c600d40aa89ae1bde0e8b1d", "8fd0ed1c337c6a8d7799aaa373d470b5a9b33183f535301378cef8c57eb06e1f") or
            ("264ae76d0716890cbad5342f7a24ea2b75d82a70db18134aa19a22e760af2f32", "27b46d5410a90885b38a597d5849fccd7dbd052859292c0b5fbd66b56d0f11db") or
            ("284c5287f25a53e0f7e0661c0ebe4e88def743bfc58a1fcc31d538e7ebc6ab18", "0829d29abed7f1c02def7124631845a0a79ea7060a7c31a1875b6f9d6a537fa5") or
            ("2c6f085efac0c9a62fbde0b51609a51f68924a4e248cb14ac66b2a81beba46b5", "5685f78aa26c7bdf2a005d8c9df3799388e4e57b0ce0669fe9ae5f787a5ba796") or
            ("2cac8cef16f8d6bae59fce8ad7033856938a65dd652e9ce3d499ea88df8b990f", "931dc96be8050cf42395f82ae96d36264c655bcce2d968135a919c49b447b165") or
            ("31c2d15dd2fbc430665b8f467c775e920dd313cc61352c66007d23021fb606e2", "0829d29abed7f1c02def7124631845a0a79ea7060a7c31a1875b6f9d6a537fa5") or
            ("375ade61249b9d71c4fb66c11074327249df9d675bcc612399572b5addfff3ef", "5fe19c4cd7497629c9031eeb01518f572df7781e9e4c5e66413e6ab257aaafad") or
            ("37a43e338000f55cb00cc6e9b3df35c0b867c32bc254be878f484a608dd64736", "0829d29abed7f1c02def7124631845a0a79ea7060a7c31a1875b6f9d6a537fa5") or
            ("3b5d02def2e423df22e4c499837424170796cba0ccd576616a12854f0ca38282", "0829d29abed7f1c02def7124631845a0a79ea7060a7c31a1875b6f9d6a537fa5") or
            ("3e3e8771354f0293858778465c300b3ee0612a1895cd3da3e1e7581f6120825f", "0829d29abed7f1c02def7124631845a0a79ea7060a7c31a1875b6f9d6a537fa5") or
            ("45eb607cb07dd60b85e9c7ce3b312930fff3de0e20973ecd90b03af86a8fa3da", "0829d29abed7f1c02def7124631845a0a79ea7060a7c31a1875b6f9d6a537fa5") or
            ("477a8d1122c1e24811fe4cdce25d7f2d20230ba0e0caaa4d388a49f0333abdd4", "93c75525d5b4e02a5487806b44a677d70367e818db93f1e76ebc4bcd32e13066") or
            ("479d50b4a33d4f0a4b34e29775368f6f3da09930b6d472f6cce969db569b6c03", "0829d29abed7f1c02def7124631845a0a79ea7060a7c31a1875b6f9d6a537fa5") or
            ("4b0cec20cb85a29e9a33df0a88aa9a29bc52b29b1080c9ea3e6264819f1abe9f", "7e8dc7bd043c3f15593a0a09e3937ad825bb203ec6f735585c4b6a894d7b5de3") or
            ("4de3ee8daad814f7f19705b098cff4932426f81a9f1caeda5efc7014395bb50d", "fb530f343a6df8b507bd0323b05dbabdc0a7c8fafb61d7556cec7977cbf35e22") or
            ("4e99067e9c4685dcfac79c5e2c4789d80497f19663b759d07d91b2147a81413d", "9fce04f6e01640ded716cfcb9fef2348786d4e92f7a0c8a9854f18218cdcf2b2") or
            ("4e99067e9c4685dcfac79c5e2c4789d80497f19663b759d07d91b2147a81413d", "d478b54a57856dee019f294db2887b7aad37357c23fbdce3dca92b1ae7a9957c") or
            ("52ca7741ce481aef04feaaefae9df98cdf1997971b9bd6f2c1f31c6063ec6e58", "9553cb19a24ddf7eeb59a0081f5c82b49a9ed66a0d60aa4a608be9f5b77fbea5") or
            ("541783887b57235aa7442a939b1cfe9d04619ec5d9fab8a2fc1f4641121b5bd7", "18c2821bbd4435ed3721f9c798c70bec8e4f4cbc5ffb8171171008fbd5f1892b") or
            ("549ee813424be9667b1e298396bf49b8fd4e3615d1b181c9cbe2ade958529536", "4f46e1f5b45d5dd82318c0c7c2f525eec547083afddddddd84a2faedea99f8b4") or
            ("667bb497dad9178bf2d68f12455e9575343208e97bc58db8dc2a8e00ca15bb54", "8fd0ed1c337c6a8d7799aaa373d470b5a9b33183f535301378cef8c57eb06e1f") or
            ("6ea5050479a759e235c494435f1963ed4149007a4e5abae0fc4053a2df50b2c3", "ec2f411af059884a7396e4e162bc52da55221cad79d62b2b501cf3ce4fb69264") or
            ("70fba7d7bdf6fbf623cb5c759370f851fe45bceb6f83875673a77a0fa4f99910", "5fe19c4cd7497629c9031eeb01518f572df7781e9e4c5e66413e6ab257aaafad") or
            ("766c6ededaf4abe72c32ee0e1fb5d8f2453d671b794ee0cf6ff6bcbf0ad8984f", "5c2139ee2b796e72a70c3f943171360af7a0bfa4d9b4d37951a2a38a3a98f357") or
            ("7ab7408d0c5c2e26bed06db69c7ec09048f59fa552140a5de9c9721ed30c76f0", "d5fc770857823d15cd3310b249fae527c24f4c1bc3b9e9a3a87e39b47d49b660") or
            ("80bcef2141df2b09a932d048c044c3a95603fa90206ea23c485474e128b78882", "0829d29abed7f1c02def7124631845a0a79ea7060a7c31a1875b6f9d6a537fa5") or
            ("825db10a74fa945febc235e5f59adacaf419c10fd4bf46969f2907729e9b378f", "0829d29abed7f1c02def7124631845a0a79ea7060a7c31a1875b6f9d6a537fa5") or
            ("83676f3a1c8b3b6211f4bf38e785978c1f4743a86e553b1ace55f16f50a51910", "0829d29abed7f1c02def7124631845a0a79ea7060a7c31a1875b6f9d6a537fa5") or
            ("862091794effd8b0ae396e4c5783ea208a102f62fc142a392918501a8e99247b", "067d728d5807a15371b95a9542081352b612cf88f9bc4fc852a41c04ab419824") or
            ("8efa3450674e919665efa7400e19ca4055e7c76fa9c44558c7ac41776f1adfde", "0829d29abed7f1c02def7124631845a0a79ea7060a7c31a1875b6f9d6a537fa5") or
            ("922021f45d6a7b3afc2323376248dd44c788f0c4960e6bdba99fc13154493842", "80b5d6be9bf973349c974707660e7faf59bc4fad8cefe6504d07f23286c7de9e") or
            ("960c4e44704e52b914997fed950db8005567cca67201aad7ec37f36858e8384d", "0829d29abed7f1c02def7124631845a0a79ea7060a7c31a1875b6f9d6a537fa5") or
            ("9903f392a8f86ae3396d275772ab1020f2cd32804f92f9b05017e71d19f82a5d", "7e8dc7bd043c3f15593a0a09e3937ad825bb203ec6f735585c4b6a894d7b5de3") or
            ("9ae499998f807142414bed59bb18e88b860d3bdfc618a4070e1083047662ea5e", "bafc93b594d46aa7a2b57d46d9dae53710dca8a04de8501c98277712ddc08919") or
            ("9e933324d729f2b2b8d170c2f006f1ba566507d6b57c6487245ae617dda3d9f5", "0360d409e2d8e88800d3e709a96761271d0687e0deccd691c15992736c202f66") or
            ("9f675177b00313c7e07dd3a146815a611b398eb8f0e1dd226c7ce00d3ea04540", "455d13f2411d53522a5b170a90c5a19bf7197fb9bdb8d5d6a5a41cad82110ba7") or
            ("a089b13a86da6738f9968ec1eb7d68f8825b7000dfa2916cd0a04e89c243ed9d", "d96abbee94b89b573fa34a50de25b7ca1016cb3b14478209985207b6984e5f78") or
            ("a693f98549def394e56f7133f5fc26b618e2fa6cc933f9d0e9b5a0194553a5bd", "9cd8ef2b5225b7d938309f0ee63b9ea56bb499a750288e5e38d461d9f9ce5264") or
            ("a693f98549def394e56f7133f5fc26b618e2fa6cc933f9d0e9b5a0194553a5bd", "a3c29a61995b9e22143d22f71ddb716c52d42b34f7a4e839fdb213bfce7b8b17") or
            ("a9c807d73638865ecc0e769a8c524f981d723c0148bf797cf8e03df24b9f76ee", "290094014cb00967dcae169bfd5d2ad4237b93c2baa64586da02b78f40d7b3f0") or
            ("b5b802f05fa4e62c2f6f4c617ff6968b7ed8f8d19d1496c6eab131f02bbc7fff", "f30589d03962864cbbc8edbf304de33f01792e6a16ac952c226abce5983b04b4") or
            ("b88b895a9722d6a433c7251a9831eead5bb03b0a05e522b66f1426fc6e4245cc", "24bf45d0dd596cf7ea5e2c2609bec9ead73f844de6b22d1da9aaf20c547f3de9") or
            ("b88b895a9722d6a433c7251a9831eead5bb03b0a05e522b66f1426fc6e4245cc", "a7b42c48d69289e635db46dc08cfca30739072728a27445f1090a3b8e60941d4") or
            ("b9770311d1a83dddefc9bdf1fb43239b03db331f193a61cedbc05e4c8279ef3f", "88f8417272f3e8bc28b34b059daaeb435852236cd888fca56282fd127d8c4e66") or
            ("c25501c375483fb856340eceedc985b27b39f67e4fb43b3f95a4c1f66f27c925", "c640508f5c5ff43ff34d88705a0c9b5d615d240dc431243ba8309649e0460df6") or
            ("c26afe299a5e81e430e1b476b9203c5fb1934a6cf94f62a3db995f8fd75f2628", "d0b7cdb37d81419f54835e5bf1761d2c3b21a285695b0cd67bf336382d34ea9d") or
            ("c61575080df3366cb04904138930a1a5731ba86d842baf3da7ba16d244ffaf47", "0360d409e2d8e88800d3e709a96761271d0687e0deccd691c15992736c202f66") or
            ("c78d52153dea4f8158ca00ff9cdfa15342bc50a174007b195f707a9e7f36f40d", "0829d29abed7f1c02def7124631845a0a79ea7060a7c31a1875b6f9d6a537fa5") or
            ("c924350b8fa9178b2686010b1e546c07812ebe878835e598c095e6a1f298633b", "7be739b6f646fdaa9e10f08a36179c8e0834d256ce034c1a00b799931ee8fa4b") or
            ("ca9e99060649b65067103c2c94a11b6cfffa896a7b4eba309bb6ea17ef4006c0", "12a814fd21adc6d343f60f129b3fda840b51c665455b2c9eaa4a711a99f0ea2a") or
            ("cb6f0880398639c8030935956c889cbd87999563a037db1f8ea2184f53b025a1", "b71fb3be1b160c800a896cbc0bae402d975048f01e97cc5039dbe5ff5539c71b") or
            ("ce96a520f76a4283a8aa56189aebc6bf303c7a46fe96bf3234eef1ca8d36d4b3", "0829d29abed7f1c02def7124631845a0a79ea7060a7c31a1875b6f9d6a537fa5") or
            ("d37b9b4e9e7150d2c76e1e83999a6358c98335c1479e0a74a35da8b5805eaa3c", "74b58a03d490cb940d1a330afa1601cf579bc79b84a5235a29b636bf1ef3c317") or
            ("d3f66a05795f3b9103d116e863e174874939df601954757ef30de3338306ef00", "0829d29abed7f1c02def7124631845a0a79ea7060a7c31a1875b6f9d6a537fa5") or
            ("d4080b259dbce413dd576e35b0e229eb50b70488d6074f8468754c6dc62b7a5b", "e6c417e12119717ac7d8617c46f926ad23dcb49fcfa8289abb4e39e586eb1311") or
            ("d75b14a40ff39659bf237d3181fa7f75d8c2920ded54b2c806523b3e9f1ae720", "12a814fd21adc6d343f60f129b3fda840b51c665455b2c9eaa4a711a99f0ea2a") or
            ("dbf061baccc62d1ad20216f99a3df94e677f941af5b28462a346f1dd470b1e0a", "24bf45d0dd596cf7ea5e2c2609bec9ead73f844de6b22d1da9aaf20c547f3de9") or
            ("e3b739b1cd971e70ac6dc2055a451d07b3ce36052bec6251d241228b6fb0a789", "0829d29abed7f1c02def7124631845a0a79ea7060a7c31a1875b6f9d6a537fa5") or
            ("e7e0d4147f94f62cdb5759d25dd0758f5c56b124eabf4efaa4531a276c374e21", "ce3d22c6faa3f08532e402401085b23dfac7a55db06b4afda975d43f67094586") or
            ("e80a27fe4f6253ecebb1becadba86ffd296f7651c0c43fc65052ab9c475d3661", "d8f1be039475a6ac75089fa0066417dafce664ddc84e701431bd4bc37db9df7b") or
            ("e80a27fe4f6253ecebb1becadba86ffd296f7651c0c43fc65052ab9c475d3661", "fb298454831d4b84cb07419de7947ae18b23387068f802a9da7c831f41ce1c48") or
            ("ef340e00e49630aa5b5b2cd8d94b46cc0d3715cad66d04a00a548ed9ca511af7", "0829d29abed7f1c02def7124631845a0a79ea7060a7c31a1875b6f9d6a537fa5") or
            ("f288d76362edbd7d87f7029c02ea1ad51b4bc76d8c5c9b224d525b72f210307e", "a0ca4db3bf83825f82c399a619adf1ab5d1ebc14b18f790faf1cf4baba7624ab") or
            ("f39204d6f543c58cdfb4529d04ae95f45c707c0ddaf65c7411946d29db5f1bd3", "f17be7495b8e537b319667f20df9c45a7131e2e878469418bfd0551f7dd17f1d") or
            ("f6f6bd0c0e1edc797b055865decbe2bbe42b7dd01e66275d165be0f4fbc12864", "a0ca4db3bf83825f82c399a619adf1ab5d1ebc14b18f790faf1cf4baba7624ab") or
            ("f74746abb5a166b4ef7cb97810ffc27c2efd5391a76cf796ea342bd677dadfed", "606e1f7cbb7af71fb3d792dcb988fe45c13ff7e4908faa438327d031d9a6c259") or
            ("f849fd08e03bc6e5f0c75d2031c16a39ab98d6b75fa8f2c10c95f2afb6853ae5", "318749fc41bd329ca22817a4480c64534c29fe92a41f8e57b704c2a3c0227365") or
            ("fb610033d26dc4f10f2cd29ec02ed8604793116d3959a4f29b95f34acd0bd3e9", "f8058535a539362bcedca2949c2054b31d27b9ba4f97657b21f83677ed1d8397") or
            ("fe99a33e3b758671479506ea4063281c47b4784047cacf5f33f5904766394898", "e5b4b26d99b9623dad3ff034aa38a1a370158bbc44c36606421ab3859606d3a6") or
            ("ff8d330cdb197b5620cdd59f598cf9b18af48fcd6d4968244ce8f881734ec86e", "27fdcf5f768547555faa98678dfdc5228b16d37e3f68e76741d6a97ab9449a43");

    static bool IsCapturedLevelTwentyEleventhFrontier(string dataHash, string heapHash) =>
        (dataHash, heapHash) is
            ("00bfb1b986dd4c5ba76334d9f8aa6c933e37e4ecb453c518f6027f7b864b2f19", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("03b5688395cf95654bd95c92fdb9c83ca26becfc68635e51eafa3a64c52c7707", "e89a26fee0ef237b11b0c5e4aeadf36d9f65cd27e02d28da02c6e328f7a84726") or
            ("0467ade25c3bb973968f0d59d2688bac115f2d65402751ae8714cc82874cf028", "571dac0315f2eb99d2733e297f28639516df20b607943cc7a8c30e3d3f3d36be") or
            ("0513653875db26740fc400933dd0ebf0255e3cde97d3ad4e4ad422eb1123459f", "b27c78fa6ec9e716d457afb2dc50005159406b5a9cb2a0d9a7983cf033e770d5") or
            ("0610256741078238671eab73d84149d8c3e5c62164a4bfaa24b4605464f39080", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("0610256741078238671eab73d84149d8c3e5c62164a4bfaa24b4605464f39080", "e7d55799aa0f5bc53cc61dd0eb0d1a1828c823eda84ed0505c96711b40085566") or
            ("06533b6c10d04b4c50073b8387a6c8437b7c1b627ff047d923250b04175fe44a", "db2fec65a53a78d7b5d99321999a804dee6913a4ca525df2f63454c6b682c1ea") or
            ("08b0f87d6eacdb54212402a8060871f5bef3bf5af9c83965a82c4bb1de10e2a0", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("0b23070c7e7c35fca9c5799cfcc83a8e9519381599434a50551bb328bc5b8432", "3b73a18fa028048936d2b4da38f98a3a586ac2365a25077fd867c19406861dd4") or
            ("0be8652e88f95c817899d18d7219eeecb357d95b88e32872fcb9efb780aea2ad", "556610e1712110ce90f8ec5be2d33843d626fae6eb7e87e1a01c67b61a7c053a") or
            ("0e57b1fd041d01b80dc6d2fd5f2b770e4bc2f0357aa57dc5068b97db8af70734", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("102682932e6b4643da7f0431cac70a50c7b401265a6815beef49c1af435d99bf", "3b73a18fa028048936d2b4da38f98a3a586ac2365a25077fd867c19406861dd4") or
            ("11a9dbd991d74ba1f4ebe4bd9b120c2b53b92df7d22d9bbc05cadbfdeecb146b", "cc5b1165d4ceac9f4b20961cd7704ee53dafd9b162540e57de12b62a967c725b") or
            ("1332711fb6ed91ca40774025b46d89c0764221206c8e4780481f6ff3c5f37d86", "2917a8cbac8d209fbefb234740691cb0a3c5748c6db137b2736656b49f7bb416") or
            ("14c3206371e8ce485cd40f4ac4472bffdbea37e0d1b0bf782a717e89ae7692a3", "3b73a18fa028048936d2b4da38f98a3a586ac2365a25077fd867c19406861dd4") or
            ("151483bb856ea6e3c4c00149267b43079f7a570248e9d3b15265500b742be949", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("15b2f3003332f6f7112982052c1b2eb3d02cb1d7d39599ec6f9f81986cb339f4", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("16cab79ad535eaf8e3b87ea240fd7ade2ce96a3a4c30650a03a84382c3d1406f", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("18f6f8b4c3698164224111d26e32a1b51ea188d490d602329dd88c43e60d91a0", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("199e70fef222cf51084bf85ca1ed20cab13c30f67c64f3ff82eda4c5825cfc36", "70d03e1e7e74f76005697154f14a252c99a5d2667ee43fbb1341db03aa0fa2b7") or
            ("1b01e3757207786b92e372d563314d05b193f98a533de596fd2c332c2537d026", "26aac328c1ce24b3d336bc8f27bb0c253fae3a8a12f5a6c2dfd80e1f5b106f22") or
            ("1b1d3c016fc33e010525ab02ec5c061e406c17a16ad60fa673aa84b0bc917a81", "a490ea64ef1ae487597e80289b88de4c469efc063010015593f11be8cc8d02e8") or
            ("1bd1a3af1d37375811130568838516c674822dfe8182272b67df87eef48da86c", "aa7c3b82bd836c2e2d20f682499c9b6bc5aa7a07ed0edee5ac77ef299ba3cf8d") or
            ("1c9b18cbb4d4e73b1af62622c155997f0db50de32ac69d6ebe3ede9028638feb", "3b73a18fa028048936d2b4da38f98a3a586ac2365a25077fd867c19406861dd4") or
            ("1d21c75f936000a89054a753db1da1fd97f6b224a2f2b6b6593fdf7b42cf4fec", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("1d6939b9e7628fd47bfd0ed22de6e7595a392b8b6a17e7278debb2e37cb7a731", "70d03e1e7e74f76005697154f14a252c99a5d2667ee43fbb1341db03aa0fa2b7") or
            ("1d7fad5d96886af061fb6bea4b3bf28c8db207e89c58195a289160cc29433ba7", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("1eb20cdcd72c4e3b25dc252f4f4b83749379bbb03ede3d91bf631dfbbe060546", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("1ec593091c225ff88b545dc2fc1c8541ead95cc0c7f8dadff3d37a86882dee85", "90fa7a91ab15544e28ac14507d084f6c3bb1bfbcf4337b5305241ccdb7fe92f7") or
            ("239320a4c722d12025adda4179630a1d9b04b49b8a49cfba6db27e006a045b16", "b27c78fa6ec9e716d457afb2dc50005159406b5a9cb2a0d9a7983cf033e770d5") or
            ("23d74a1d9440ff3ff97ca8e59da9d5d1674a836dda9eec100bec210062a74702", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("259244a9d2c8754187196bc944350852a796bc0ed33c61c1fb557d05a0d8eb5f", "d1d29f22a17ca9b328c35c5cd956fabb01ccaffd46a48f9d901638339145b211") or
            ("261c77aac6a20e7b31ca00cad94e5ec5092469ce3c0065cdc8764fa3acf3e56d", "2d96e1b9939c6143cbce00e9121af5180e3691406d025c3f7cd7919dc3fb3dd8") or
            ("28465cc5a543b121bf90bc07cf66c53bb93f1793c95c4d9afcc22d82911c5fb4", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("2a02e6b2cddf88d06ce9cc86215e71cda1e71e52db55d6188da1be6b85e2ec24", "f7533a457156cb637d1a2947ba45d2791ea2fa3edc0254fab3bc12a7326441ef") or
            ("2a9c346aa55e1f99631dbad403c350c26112db172ab9d0eb465a99ffbccae5ad", "d1d29f22a17ca9b328c35c5cd956fabb01ccaffd46a48f9d901638339145b211") or
            ("2af2977c21b3fd8d1c2ec5d103edca4cfeb87a6b9a22678f28fc873b62280a4d", "cd1c30dae6bf1864926c4523acc85823545cad7eed79ca044e0270138b1a67f4") or
            ("2c768b7580b916c7fb89d39d13bcf502228862d4365b42d307a256919b3c0801", "ce681fc7a17c3955793f9f2c951a95315964a18335092c9fc9d140572c2987c8") or
            ("2c768b7580b916c7fb89d39d13bcf502228862d4365b42d307a256919b3c0801", "e4aec6b59b2b1a569c8ac69eedc44b488aad07222c04e54742cd523d51edd622") or
            ("2c8b4e1d59be86a37a9da559e8d158a4a4ed5e97c0d27a235ffce3cfd8fde50b", "521beeec7a3f9fe712b972f16224fee7c22e445c8f0f07523f22b52a45323054") or
            ("2cb496a5d5fd8098d8d4d0ce935a6f4d91205385eb3d6326c7338eb0a63dd522", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("2cdcf7216708a3cd20a563fcc28b8d3b70e6a1d45fe53e8dc04a60cd65cb5a49", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("2d85c1ee67b97448bfcb97ed3e6c86cc103ac7a24455da9fd1f419e9cf01a6de", "3b73a18fa028048936d2b4da38f98a3a586ac2365a25077fd867c19406861dd4") or
            ("2d9a9b9823cdc32435b3d0fbb5cb7d10535fbec41d64b6b1940cb8f525703534", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("313906b6af685b74d6b4709126e4f1bbc463cd16674ca6b12c861ba1159c4c00", "d1d29f22a17ca9b328c35c5cd956fabb01ccaffd46a48f9d901638339145b211") or
            ("317bbbbec7165a09cce25581e60d6270e5719a467599e18ec5560445108ecf19", "41fe178b42a4292f6c90d7274ab2266829e02c5d42ff339aa00540d9d77d781e") or
            ("32f6bb1526e9340943fe59470e4b904727743c5f9906b63e415b77cee7e166d3", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("33177e77d2307fd4b6d74f742657f25c30b8bc9abb67a7c161d6deb01363c944", "3b73a18fa028048936d2b4da38f98a3a586ac2365a25077fd867c19406861dd4") or
            ("339124c990db932615db2263b21481741709358ca6fc1a34ad4baf898ae46b4e", "e813133bbda159df5b2e02869b13b31d30db22dc866f069c110db38180550730") or
            ("3410079fe4c73baba4fdb0e87a8fafa529878b52858fe0d3ceae08a6c4f971fb", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("34a3da295fe38d6ecd0ba30e0f2636f12fe05999103465d632f63ad482c5b1ff", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("3591670f5f338c96b29df1dc15e6cda6b6effad437239ba26141a6c1abf25dc5", "3b73a18fa028048936d2b4da38f98a3a586ac2365a25077fd867c19406861dd4") or
            ("35a5af8c9d00186ea66ec7c1da3e545c4cc4a559c4d3d70639e57b35ad9d8f81", "8fe6c7b88bf5dc199c4c9a72fa6261a51dee93000ef24a5b8f5218a9cc87eee9") or
            ("35b3d471fb187ae735a0513c72bf028fe2f8f0ec16002a443e8e5a78e1c4f7d9", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("35f83b76f5aea2eb8122f7a905b8c978b9755d73f495676bbeadaa774ec9d471", "f82b9359cbfae2f79092897d1acdcb63e260356ae537714da7ebf8a214448ff4") or
            ("36681c426e4424ad91a4012433a6f9d7c06cf42301f415394bac85f7122e3a84", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("393244674e572be3fef7ae965727fbbb6fc79d8ec7676320d656027b5877eab6", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("3b7b5c17ea193418f1fe8856a9b7fb72fc266148982dc2c20894a9ef0d04e2bd", "2917a8cbac8d209fbefb234740691cb0a3c5748c6db137b2736656b49f7bb416") or
            ("41177e743064efb1d8e55d560c4b320ef18d448e53db59fd1f5151621dea304a", "70d03e1e7e74f76005697154f14a252c99a5d2667ee43fbb1341db03aa0fa2b7") or
            ("4489b74437a81ad7ef7efa72b91a7b67d3316c1bd75f9fbc01399f3e82e77553", "70d03e1e7e74f76005697154f14a252c99a5d2667ee43fbb1341db03aa0fa2b7") or
            ("452119fb2a342b2d37404a7b12106f92e17ed4920d4b1fa92fb9fd24b0177589", "da248956d1930a0bf15cc5529f13fe0133511465a811ece6f996b7e0e93a4d91") or
            ("4646b8f4933a99408485ff9e04fb22403958112fc60a7a56971a5f7b02eee9b0", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("4715506744ea68fcf2bc35157804579dd7c0155a62123bcf6073ed043a04bab4", "2e96a47cc8a2a47f062e3307517fa1551a2ffed907c20697448dbecacaeb8f10") or
            ("4ba3adedbb9c35aa2835484bf3dbdb479fb940b3bf71559a8cab112138c18e81", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("4bf2b5f1ef085fd853778c2c2ecbe5beefb1388a68cf1593a3c5e548c2be590d", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("4cbcf3bc81c401ea705f382fc521e4f2af7a71b11eef41c9f5aef334978c8add", "e89a26fee0ef237b11b0c5e4aeadf36d9f65cd27e02d28da02c6e328f7a84726") or
            ("4d3cf60cc091dca106ef23a65d5e9aa3164f8e717f5e7f8c261f1073b65c9078", "6dd831bd9806322bb8c8e648ec3e41c1aa35cbfd5afcc9eae7dd57aa7ad57c1d") or
            ("4d3dada0356b6312357e850a64cd4195d39199d252de58d7af9e4c4fa641bc4c", "0721056fd00fd6193338913350e4b4c8fd777b166da6a3167f12841cda23a90a") or
            ("4fc789e5d5dd6ae7b844a7a2fda3a662cc57126fe2e7e5acba96b6d03d168687", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("50bb05c49a875db3810bb58c776300164bc48c53222903eea9e6b3113f8cb82f", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("5383c12d58dfde81c1df3d8f6256567a8e8c76295f93ec044017904ecf259f40", "7ad549d7aac5009e556215ce58df8a0da0add0baaf58addf77bf328c3e02efbb") or
            ("53b623c63299b8c3ae691a52b25fba96b6c2ce786bc17d036c7e84a4bc997b69", "5ba074f8dd861b2596b93864d865d0cb9a21c9177c34d042ddcb589df724c43b") or
            ("548518f576423739e14ad8943b722c6f56e02b0f4fd090e5bd53e11f9c202930", "3ac5be099f07d042a7e491dc485e5830b47b288155ab2b028e9e07072b4278f8") or
            ("55e2f0d8ad418aa17976f2a6f49e6e7d3a5b56006c81d6ff20cdbe60ec5ea9fc", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("5650a85281be21792bd6913322dc6ddd6115b51a054894f03c4d2b49d07d4aef", "f42508b9dfda2b14686174b1370c162dbf23fd97151cf7b193d7ed9a8f4c32d1") or
            ("56c3300a8535d950609b4148dc66c9759ec40a18b748e505c64b092e1033b2e4", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("56e028d3078821b1b96c2381970f75c2945ea8908b2d646d64d464cc9befc51e", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("587702ff54cdaeaefc26f5ed23879c9aa78a89b3c18f60e006efb38a5536f137", "9dca960ee61f945207106a7032210614c4f85f0b87d176b4bcef4db858bd8068") or
            ("5a3d4fd65d51cc231c3f103c0e2c52f83664d3492a73194027a1e25a9c13f37a", "a6f76fd438294ace01781fe26d190a88ecb9eae363d732b14eb00d11750ae09d") or
            ("5ce8e700125e0b362b12df4b8c86f533bf8cc320561b5c13f4179d1b397a126f", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("5d2aeb1f702bc15106fabf60af736d3ab209c2d01eeaea3e684733ba90cd17bd", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("5ed1c5d8d54f79ab3b298d634359c88de1c45cd318ebe7faead480e47396c937", "7f554f3da491c7b76514ee8645dffbdb672e4f4b61f47d085dd13a5224f576f8") or
            ("5ed1c5d8d54f79ab3b298d634359c88de1c45cd318ebe7faead480e47396c937", "99d8fbedca89da31f4bf157257c8c3afcea53c9f564da4ae694ab2ba6196c878") or
            ("5ee02a3fa273e2c0876b747fdab0609cfdc39df5787058fca17770bdda6b5a69", "e4aec6b59b2b1a569c8ac69eedc44b488aad07222c04e54742cd523d51edd622") or
            ("60e77dd935804fd65088250d888444750688832e7426297d575d1262cafdcef1", "70d03e1e7e74f76005697154f14a252c99a5d2667ee43fbb1341db03aa0fa2b7") or
            ("626e4c2b925bc629481725423601bc48883418272036db583800b483bd401014", "1cc02fc677538f681f78244072e9716089e0e13110a210e05d0d266ffcae7e11") or
            ("626e4c2b925bc629481725423601bc48883418272036db583800b483bd401014", "f3560c0e35fd40863f0e2ec9df238b08b9e403ebc80e27974507100e65eda198") or
            ("62c8c7e38167938ec3b92165afcbd47bb7843ef599f32c6f813bb81022c93ffa", "90817b0dd70962adcb631d01bf564c4e075fd9316bfb74dd458d3ab23fa475ea") or
            ("63e2d2ec1bba29955d0e5df1a106e72ea1a6a12207da6e07f6f185af4bfd4c00", "470fd21af4eca87cbfd7ef0d4383e4ef914f9b3a10a40dedf131ff51e369293b") or
            ("66a3d9b3a6a56ade88c04f1b542d7143fbf93374a5b61230ca31f9cc706c0dc0", "70d03e1e7e74f76005697154f14a252c99a5d2667ee43fbb1341db03aa0fa2b7") or
            ("6905d608a1828be2ef91aff7122f773ccea7ba77844fceaa51f11f36bf60056a", "fefabd1a77e4ebc1dc2cd02845dd7c400179886e81fdd65003dd0c88f79879e0") or
            ("69826079396c8c21dc6a42e41c2c21fdda542ba1c0f3fae00fa030b236c5fc31", "7aea535d2929cb42e38af7bb50cf4ed5f3f97f29e328cfd67976a1c5b1dab526") or
            ("6a5498c1c4f9a86087f163b2b1788e1ff9ab332e23ecd0746a2aec0441fa980a", "d7d8d7144faf01921a411e3cd6a073a2e239c2190b656be5ccc442f2cb484c64") or
            ("6c204738cfaaddf9b7912926ef4c924c25a8df342d468da6bc1866fe2b5ac586", "e3204303cf65b53f3c0a9e688e41721a7726e130edab8fe29460ad4c435b5627") or
            ("6c2bc3afa64d98c83d017a10904a1007abd0bfcd2c5cbbbb4729cbdd7270520e", "5464dd57041ef311a3c4e30295c13fd8cead587d09b11f419e162844ffc6aaef") or
            ("6fbd2d1ab9967a8ed289f6e963e16bb77a70b07711778c75bcfbb923458879f2", "9ca742433d3a052fc1d7f9fe9f54912556126a679ff949f53f7b6149f9706a55") or
            ("71115190992bb75a6bb822ac9aaf2c3a4a5d2158ecb6e4da00008668f0a64b4d", "76b9b64937fdcef278b5fdbb20496b91e735dd6eb2420b61a51b245b103eb82b") or
            ("72cffb917101c11a47014bd1c0042bc410c7998eaef7b857296d493677644336", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("749a16d9b9313c49c374d7763f4b53ab02e7bbbd3c1b1c969416fd1a3402384b", "da248956d1930a0bf15cc5529f13fe0133511465a811ece6f996b7e0e93a4d91") or
            ("74caa97158907659301f3a249cda7d359961a41cf5a2cb2563b073179b3305ef", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("784fb43908b1ba9bd38017fe5cf02b6bf4e4589a3a9ff17f43fb16263ae9cd7b", "24b7ed10614287fe37c24ba037cbabe6048fbb2f96cb7c8c99e7350fa59b39bd") or
            ("78dfc8766f469415b4ff078e7636dba37d1985a27d7dd153bd84861d5b2d86f7", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("78ea4a5c5da1d7a1fafedfb6a5c506de5a82c2740d2cef12fd7524cf3a9c393c", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("7f7fd50842b6b37e39febfe6e12c3771fa323c0636aa7fb0b0f0076c328bc4e2", "a2cd228b3c860d5f1845ed3948f742da8c7d7976bc1fd56246c8a377d1fbe9ae") or
            ("7fa2edacbf8b75558cb2316966a9c25d861626d95ad6050a2b19a65b18700428", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("82c952288916326d4c08d8ac9a8b518c10420d5fdda8954b8c4366df6640ecdc", "bf83e4fddf5327c067d29654b172b88f782223f9a7429ecf9f6636b56bfaee03") or
            ("82e540eab69c8f6c910d3a3f54ef53fdc1d4e7ab7cbab439a185ae3c897f17d4", "3b73a18fa028048936d2b4da38f98a3a586ac2365a25077fd867c19406861dd4") or
            ("86031e580b760cdf6ee35a60e296f5bd86d362d474d3b96282c119c1afcebe95", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("867b0395ed96873e1228c7e743f2aa836e931ed1e543d1ba880e2f0d3a753f35", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("867b0395ed96873e1228c7e743f2aa836e931ed1e543d1ba880e2f0d3a753f35", "e7d55799aa0f5bc53cc61dd0eb0d1a1828c823eda84ed0505c96711b40085566") or
            ("86b2bacff75393089dac2fdbf20624656cd19a14b9a2a7f79c4df31334eb4252", "3b73a18fa028048936d2b4da38f98a3a586ac2365a25077fd867c19406861dd4") or
            ("86dff6d3ef4b463a907d82fbb870bca0bbca366cc9a254a4763eaa34ec064825", "9cd3643601f8b82617ee4c69bfde6f46841f008c01d4759d5587e55eea8e8c7f") or
            ("8905d98dd99c15ee459ae743ffa8bb0992a3d4ea967fde3cc28de724f6fc9274", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("8d9a27dada6fc63e50b00d04ed55fc543ce40ff8d1ee09ece74b8b85b787130c", "16c8ada1f038bc117bbc95939a7d07745becc5913271607482a66b4067ac7770") or
            ("8e120e93f31175804f0aa3d89c361e9e6396c50f643f4a18831ed337fb14c878", "ef9e7f206c9cdce4c4f3016fc50f1b59620341a2ba9b6aa553260f2a139f5125") or
            ("8ef45df37c8b601e016d72df674b90eeb49797d9318be8a42e61e48d0c842d2b", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("8f4f8df25aebcb537f3d3d167e51ed05ca334757c3a7f18242ba770ac8098997", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("8f8936a67a16b72d103f6b9e0f3e0e9eccf969f24b7824464a886a2afc22a5db", "3b73a18fa028048936d2b4da38f98a3a586ac2365a25077fd867c19406861dd4") or
            ("8fa6007e120ab386d7173f714588dc8f09038b577e93ef23918dd9b451fe530a", "a6d7778444367fff25be137c30bdcb69053bcb5e110d486242fc3d7c7748d33e") or
            ("8fb2cafae43261007a4842850077d6ba183475bd51ac6acc4a82441f9557407f", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("910f474f4454535864ec025b3a4de2fa6954c915eb99a5c62c1b101d86ad455e", "d810620ecdf10a567c4a5f2cd5be7bbe8328f78380990ee15e48c9bb52a0e50e") or
            ("9342b4df79ae376f1ce7fff91c01bf9f7b1601d96ee8677b9647912a5d1f5848", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("93972c03b8c474e5c73efa8682737cf5c918f60150dabbb6a0b4bb024d06f5da", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("95805d8eaf085df561bde4fb5bb470cb61702ff751bcab49bd60df79bba82c51", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("98df83788161cfbbb3e600ff301f216c021056b3ed8ec57fc5cf8a66712ed214", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("9926c42629f8a691d4624fe39e0c6b36d07c310ebc9e77c73e4c684942442854", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("9a318610c2983b335b86846ac5bab5812aecad9733c135d2f4f4f0b33d5ae53b", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("9a83cce467a1450d4e357187e2532cc3ae98efad6e80b7614d506e6e6457cc1d", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("9b934ed507a912c6e7b34d40b1860a0b382fea3da5b487a0a598ea64e1041afc", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("9c5ce0251c62d02ea8a07de69ce8dfd369f1d73722df53ac56599b441123bd3c", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("9eae84dfd9108f8596629240fba42cfdf352f4097590ca8ed6a4b5f3e4d0286c", "54af21003e5e023acee1767f377598a22482445103745bb5b8a1c2cde441053c") or
            ("a0588eaec51fd8d455a8484d1302a38a1b7da7cb673787d5129d0d6f6bf599fd", "3b73a18fa028048936d2b4da38f98a3a586ac2365a25077fd867c19406861dd4") or
            ("a0f23eae4566cbc9518edc79672d533c042c88ff57afb9715a41963a0c537fcd", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("a2ea98136547182c2f0a928c4d49ea3b5598d588004df2b92e9233ceb7feddca", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("a451d71b16edc3c32b61b29ba1305017733d5550a629c6183f88adc9de71e5b4", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("a4ce3687f4630731dd1a76e3d310302eff2aacdba5194f544f7781fe37a7f9fe", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("a6195879660282a13454ad8293d01c6d29b277d97d39b93c80b5aab360a66bbd", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("a678f52df69cccdb8446797dbe4ae10e04b86d80474ce86f94fb29d891a59a9f", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("a81fef504cc53b10abccb00c4606da64499cf896b11777ce12741fd7a1429390", "da248956d1930a0bf15cc5529f13fe0133511465a811ece6f996b7e0e93a4d91") or
            ("a8788c53c4ca1e372a874530e3ad72c587e05fbdcbc60cf7f9c57b33f7155814", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("a99d3699e60e33123cc8c43b3065f9603a6d75d0cb272c9ddfa6c05e40204023", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("aa3e75c25413a2e3ac6215ce56cca8e8c215917d1e645478022bf4361b0b65f7", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("aac26154d6a7b3c9c286ede38639e3c96a9163aaf7d2e55037fa84baea98c7e7", "4dd4f2df54ab727844e02c330a61824433aef2b90d4a87b3a57d5fafdf61a00d") or
            ("aaf64f005821a673e636e34b1d5064a624ed7d63bdcc7e493a7aa974f7bd1511", "d2b2015cefdb98de17b99ade359ab27cfe60704c11ec26ae7dffefbb68d1109f") or
            ("ab66baa0fb5b1ba921b2bd4bc8b2391e8c3c487e8a94a42d7c4a82f5f5d4ba57", "cc5b1165d4ceac9f4b20961cd7704ee53dafd9b162540e57de12b62a967c725b") or
            ("abe7e2db7954ffd3a07fdc59c7d155ef1d65f978c0005dc9a8de8f917dfb4515", "ca4ca43401f78804217762f6088edb598b27783cbccd092c0d4304a8f68bd4aa") or
            ("ac2d076f8f988625cfc2033b87d95dbbd9f0e0710f12ff347a2200270ac372db", "6b127eda78721f626a034684e361691da580712f6e8d3589418ca238051b1cfd") or
            ("ac2e5d0de5f656e56f5c52f4117db9044640fd9859126307e421073123c7a177", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("ad4829466d19019235f22435b9effa321419b6b0a23dcee97132c6055bfad86a", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("afc2a75674c6097b678e16eedb9f85110d5ab6322b3d2a6602413b96813da82a", "e89a26fee0ef237b11b0c5e4aeadf36d9f65cd27e02d28da02c6e328f7a84726") or
            ("b3ba3b7f4a661776916d6bcc209b2886ed685ef42bc9e7b9fe3d5c3b35b8431e", "41b4464ca19b006436fd1ed2dc387d43b7e9658b02d3db807573773f52973f82") or
            ("b4e2f10d711b5d82d4e916ef4ba9fd77efa5b7d9422c38adb34db4173cd2715f", "41242c8cb7d232dd229f5815efcf9660b0dd2f1a9cf6bd1bb4334db6434e4262") or
            ("b557e774aeb17a14cfc607169cb6676de46bce1cf62e3b92eb1afc7c3450d7a2", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("b5bb118f4bd645fbf0aafb68aa0ba8adad2b8b57526cfdf048aa717aa819ea77", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("b616d2488df7e76b5d3b7cfca98a4b0019611257fef1430236107bd627fdc4b1", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("b6c71a159245c88f3d215df8f720ceb6031457715cce5492c03785e8e3e2a413", "ad9f4c38ac17cb0328bc7ed359ceef2bee9314ba3dfa56f813433f49378e0417") or
            ("b7825dfca5a50684b0868ad4ff1b84208aec6b72151241b6d5ee59a94e3df88f", "8e9787aa84084fcf3bd3603adbbf2b07ad21382cc4a1ae2ba3643374c25be83e") or
            ("b7825dfca5a50684b0868ad4ff1b84208aec6b72151241b6d5ee59a94e3df88f", "fb4d5b0f0008f3d927e902b63fcbb20e58dd734c92fec446314aabf2a75ad870") or
            ("b7ff3d59ee4c0f0e7ab35d59fea657207ce0ad134243ac085cad06f2b6d1438a", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("ba84b72282c8debd8ae468f37fb41eafda11cea9eb9c0daad54facd778425d82", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("bb26ff865784097664f91a8cfe5e94535ff6fe551a0895de4a0e39695d33d400", "dbe70b9bc9f52405a1eee8bcaa7897baa012888c40547d2448157e0bfceb5e3d") or
            ("bb547a95fb4174213932445cde8e3873436564ef102884bb961968fcdb84f5ac", "11432556fa44930695e0e4137394b07878a6a2fea779d5b824c8b3fedb1fc3c6") or
            ("bb547a95fb4174213932445cde8e3873436564ef102884bb961968fcdb84f5ac", "302b66f6adaf2929b0b6745b3f59a23fc1a9aa15c74196673ec3934608a1c600") or
            ("bccc669c953343e84af592b7a2790c0684f10236cdcb4380d41176e027edabce", "dbe70b9bc9f52405a1eee8bcaa7897baa012888c40547d2448157e0bfceb5e3d") or
            ("bdd539f26c4b0f8187ef8d12dfd4f476c444827a65225c2ec26be30836d6579a", "ddfc986f91155f8c7c139b39a9a5e9393b4a4d7c398d72514ae4cf6ca2bd352b") or
            ("becb0e6f8d2d2a0c97310148ca5b8b3c39e0a12279470b63ccd3fc2b1a6ff715", "aa7c3b82bd836c2e2d20f682499c9b6bc5aa7a07ed0edee5ac77ef299ba3cf8d") or
            ("befd196e162bc11a738d9fbcb0e762358b396a226a181a153539a1e843e6e7a0", "8214b5b04774b0cb8f21129fa4d2f054206342f3d6330e4edac3e4fa869f56c4") or
            ("c051a79560f313f103f7344d0f78c424a09624bf04d9ab5fd68e1bd6abbf0627", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("c0c7b3d0e8f931dfc51f063e72dedf713c985041b7e8eb42107a444dbae440fe", "3b73a18fa028048936d2b4da38f98a3a586ac2365a25077fd867c19406861dd4") or
            ("c4528c14a58cb443255cb9552970a6a966a69054bc30b27ed7043b9bd2724c76", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("c4e3460d0e8516972fab5b392b45033b3ac7beb324d8656364b06736136ebf16", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("c4fde37377200737bc8779f0cf17371e042a5fee623a64f1c5f53f0d956457af", "9ca742433d3a052fc1d7f9fe9f54912556126a679ff949f53f7b6149f9706a55") or
            ("c5b6a49cb9c2a860711105e48ebb727a908583c8f2d32be8045f886061336b46", "50908b716302fec93010aa2d19779185c66542491d4e6dfac37af534d247a244") or
            ("c7d6810492386d1eded4c26192241fb8437177f4893909663371e8b0d86bcb28", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("c86322e82d32198c436b96ea6ea51839160a7f2a30a23a91b4ddc27f172c4a5f", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("c8cb7c2767a0889b13a737f8b7490377da12f541b8673eef9a17bec5f3ffa79b", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("c918951bd94739973ba47fdcc5778a1d654fbc41fdbd1cf266e266cd8786bbda", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("c95696e150d73ddb336f0bcfd1c941b4d1e65d0c96414c3924227ce0d5a84ef0", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("c984edf53e4a9e2c222dfcb2650a06b05e2822b8e1a7901222507c80ab7b267a", "6cfe54c5eea7b2dab8273fd4d4dc5d2764c4612a1ea6b67b2703e07cf0007621") or
            ("c9d814598904fd97f9368c5fda68b4b03b60bfbfdc674fcd384eb11959e680f9", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("c9defd353de15762135fbdb35456329def68b00cc4d3cb6cecfff9385118aaae", "d1d29f22a17ca9b328c35c5cd956fabb01ccaffd46a48f9d901638339145b211") or
            ("ca3bb0b3ff8ddc8b7cc2fa02752558ef93c676cd488458009dec6b5e8cd2e039", "54af21003e5e023acee1767f377598a22482445103745bb5b8a1c2cde441053c") or
            ("cb80bb15d5cfd3badb58cb1ae199f00dfbc53000cecf5c0cd55b007503744265", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("cf0f61f65322361214ca8551dbc169406377be23df0fa9179861390ada805ba6", "82058c5ea0d6b853439346d1458ee5464d5a423d65d1605a717dcf248bb389b0") or
            ("d0abb9df4892ed8b3ca91e5679de28553882e338e1c5e82d8c43ba07a14ea428", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("d206347c74c1758d144baf76923bffba4377f05d0f0cced61f947492e962bbc7", "6cfe54c5eea7b2dab8273fd4d4dc5d2764c4612a1ea6b67b2703e07cf0007621") or
            ("d27c62b7f799b1801d7d33f514723b9f9ad5ff716c76b26bc8a9556fe46d7224", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("d6644dc979c8092458244012d3b3ebc2e9e5431491ee6dc3c1e59655f93f6dbe", "5980e3e75131e386c1e26bc290a213dee5a780aa61e6822bf019fbf46db77b39") or
            ("d7b4b6678ec24fe39b4969e51e503e0067b44cde522bfdb43233f21c99352003", "b3bc2b18735b852dc1cb227c32813e83a076ecdc14b1878db1ad8f0442e9baab") or
            ("da459ac6d676a0f41f3853923ff386d298332523bc1ea57b14643d53a7a1f546", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("dd882a2dc427fbd6ed94c41b3bc68953e8f3b4c3db58b3707a6f1d2f286e7c5d", "25210c6a8f2aad0e01cc208651c85cffb645380cb73401527a421ffe7f4f8626") or
            ("de9bccb1ed9c51cc28f57bad6363b1943d5a6daeb87922e50064f3aa4fe69bad", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("dfa91fa352667f0770562c6b2247e7f32076b266f7a84ce38418bd536f627694", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("e0003b83ee91f0336e2a161ef9b5731360e2ea11180ce71188523a2b89e9986e", "3b73a18fa028048936d2b4da38f98a3a586ac2365a25077fd867c19406861dd4") or
            ("e070c6a46e2a3b4aa60664d28d2c5b8fd7c211130da717cc7bec3dd51efd6a20", "2d362b55e0580b500bebca8df74c716d6c289c5601a95e6e4c8865ed29bdcc80") or
            ("e0cfc8c38b15f306beb0ee9567bb20658a9b299d4e2c9fcaf112455ba4ce0499", "3b73a18fa028048936d2b4da38f98a3a586ac2365a25077fd867c19406861dd4") or
            ("e247d5906e54b4b360f29e82ad87d0e5aca62909e72d420a69cccb57576da261", "3f86672613bec3c38f1a67d77e2b8d6983ba93696098f2cbb03041265184692c") or
            ("e41ff2239a33d5e9b7aa06087d547bd0579f53617373f662f19364d6640ba1a7", "7a69eaeb63f0a52853817e6924edac4b1391320c97a1533fe33e20ad36a45018") or
            ("e560f3458c442f985f02ac53d0c6683b6411fa87757bac68cb7be2ebedecb1b4", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("e6a4c2ec4910e9e0f7172035da2fae8c7d19b8fb11abf52b4d6e8ade192e67ac", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("e7193548dfe69f5d70b2b9bcd06c5bf3ce342f8df8db9b5686cbf4691022a88c", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("e7482a928ed439d69d4cfe86f42ffabd66cfd1194c7f333daabcf9af6079bebf", "b27c78fa6ec9e716d457afb2dc50005159406b5a9cb2a0d9a7983cf033e770d5") or
            ("e8a7f919263f62072dbbf8ddec58f96440d566573fe13eff63b85e12247b27cc", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("e9fc73c9dd42daf938f8c1b2d8f35e6c7dca63d30207a42a1753197eb9bcffd6", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("ec496bbd85aeb9e4734da39c7ae9645a42dbd28dc412ae8da6d25887bad3c998", "6b127eda78721f626a034684e361691da580712f6e8d3589418ca238051b1cfd") or
            ("ecca7f7a4a530b53f86811968a9db60d46d301f1077fd81b61418132603cece5", "3b73a18fa028048936d2b4da38f98a3a586ac2365a25077fd867c19406861dd4") or
            ("ecedbd8d6c0497c6d589e7b5af360309a1a5e58fdfc676ebbfeb942b8e5f6c0c", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("eecece47e9b62756d714cdbcae35cdc5887937a00847b05ee7fb2a85ed3500f5", "c144e1988a748cf4a0f797326f81bfc1c4f0668578c8c51aacc7aece1e9ad4af") or
            ("ef921930760b75b3b441da3d3f465898ecb805b6e4543f09b38810b11970ef9e", "2d362b55e0580b500bebca8df74c716d6c289c5601a95e6e4c8865ed29bdcc80") or
            ("ef9c2aac85ebe66801da8cd4a4b1cae106678e557296d53dc0e6c0df37702d60", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("f06aa2b2ceb388dd0299385b5aa140dd23641740eed84b37e65186be39ffb8e8", "b27c78fa6ec9e716d457afb2dc50005159406b5a9cb2a0d9a7983cf033e770d5") or
            ("f0ae95b50bd14c3ed60c6dfcf77e6aeb87b78355d9188c0b9ebd31f536a822f9", "a490ea64ef1ae487597e80289b88de4c469efc063010015593f11be8cc8d02e8") or
            ("f0e74e33e2f1a6ac79be599f195bd3dae138cd5d6032b67669f460e11d961aac", "3b73a18fa028048936d2b4da38f98a3a586ac2365a25077fd867c19406861dd4") or
            ("f21e2e20ece0ff030cbd306442fdc1bd806e2fcbd06a00d375457ef50ac206a0", "3b73a18fa028048936d2b4da38f98a3a586ac2365a25077fd867c19406861dd4") or
            ("f262661f09e555212d99f1998d6801e781eef92fa27078408a69bbdd6053dfec", "9d21169ae72318e4aead78bd6a91054c7a9423c7f60cf34319a77c2edb84869a") or
            ("f2a7c9a46a1698bc77a9550c113b922f2ad42804f66467af2be344f7daf4bc5b", "93dc62cdaa2a9166802cdfcd4f7797f32563205ab9aea66d422f1da6d511deb7") or
            ("f48316ac60b2846f8d206bd6c532f10e2fb3c4ef0f1c27d7338d404b0fd65bd4", "bf83e4fddf5327c067d29654b172b88f782223f9a7429ecf9f6636b56bfaee03") or
            ("f59c5a90084ee143431e6767e7a95ff0b0171ae82dc61042b61454393923d537", "9dfd318ac4f49be4eefcaf12e3e19f561dd521d34ba18051af7917432ea8c26f") or
            ("fb30d2188981740887edcb52c354f33b2368c474f26a5c369bd280108bdf1d90", "b326f18c602cfe5624d99bdb1139d92ab4b998e15e8e7728105139b9a3c79389") or
            ("fb9f61bbdc60d6b15b171d44b95fc0d3312acab1ba4c640f60230a06c4434412", "f82b9359cbfae2f79092897d1acdcb63e260356ae537714da7ebf8a214448ff4") or
            ("fbe03a23fe0240336a9680791a7370cef8355f54a1b4acd9c26ecd5e7d106b54", "dd4bec64b354372538fb06ab1a0bb223a6f7f79ed3433ef071cbe162ac2d05bf") or
            ("fda73ec9ddc54e3428ca7cddbcf16904fc12f5f891a26585ef8b347341f832d0", "2dd38fb722ce28edfcf8086fa8624936b2830bc9380853d31bf69fc3fc28a994") or
            ("febd54d90b4b1af9cdd4d31e18ec4154fb3ec31d179bd5f652e4acb1c78e5368", "f82b9359cbfae2f79092897d1acdcb63e260356ae537714da7ebf8a214448ff4");

    static bool IsCapturedLevelTwentyNinthFrontier(string dataHash, string heapHash) =>
        (dataHash, heapHash) is
            ("7f7f46cdef228dd2d2d31035f49aa6bf323e87690dd4650afb572ada9ace24f7", "3bbb18939383e357d15a9cb65103138815b53ea13e84e158aec005c7ef9c2e3a") or
            ("8286323d384504e3f0a8eaedd07bae83e90962a9ffd65ac1c1e0b9e73a2d8668", "6ad2405026f1fda1f62bdf960bd211a520fc12ca64501e5a6fc8048c382d9154") or
            ("a0cdda39fa320e31dd4c0cad25a781cd7c5486b2e3e5b7614c0b0ff453ccd096", "36988686b8b913e48ad0e47cd4444dc88d0a856b1cee43113ec65efcff012ca7") or
            ("540b4ce4af3179dbe0e7d961e7fb164a379fc8155b1c1f54be26bed074e7cdbe", "6f1633923bb172348abd3c69a1bdd5c8db36c63b0176b768e20a02b8defff517") or
            ("735aa954579d5331ca03aa8ae5c1f1ceb3ddd3479b9f77a3a753e66022e87324", "3bbb18939383e357d15a9cb65103138815b53ea13e84e158aec005c7ef9c2e3a") or
            ("ce52d689af41410760392290080cd3bc1804073d636186b554f1ddbfe60d364a", "8fda422c6149c3e2d259cfa611acdb840f6b155c642cce27922ddf9ea8c2f9fc") or
            ("9b3f4e692382cc63bb985977203e4a5e081367bd3ee4011e2126035fe4b7ea11", "0980b628115a0074360e7cdca0112a36f8947709293aa827b5b209395e7a4867") or
            ("5b613bb5c3c6673befd2d57904f78724d119c4fed50db99aa6a2c8d9f964f51e", "61479450e27069fa7315494c398ad38ca430bc8132d4164b194e687d8c23c73d") or
            ("eef46c36339933e91f1be0c456340f5d924f1eb87a3611a089146b9c338eea26", "f196c92b7e5c05f39957f0db2e2ee2b2622507755133b97362e5b04742a7ca74") or
            ("3c5fcc198e01cd8d4b90992d948563308ba03e7d8d664566811c5d5b8be2fdc2", "ed0f011e47e43974346907cc57c1955917c7c418dc96828d1289dc7a32ee2692") or
            ("d4b151a3ca4d099808859ef9a63ed0f5c928e18dd503b02225fd8a3a87f5d3c1", "570b0469391c6d2ffe5b269eab973325f22760faee1a9ff84cf049a3574bc046") or
            ("cf65871bbfecc8b9fa96b394239f17f9d6423a38206eb8ac805b200490b50d71", "489f40a66d7a5ca8ee601ee0c84e24ae0e1d382018f51ceafafcf215e71dc6c1") or
            ("4a036fd5a6f0cf061ddc999214fbaf413299f07ac59f0e0c600d0287ac239c9e", "ad9489dfc2af11ed154ae352489f166b8ed6ba28ad612860d24d899e9f3b54ac") or
            ("ca60243069a5e50b68512403af820ade9050e5a211a4131668e1d3e20d58a15d", "f65996f169c49de3f4748cf634765a490c0f290ddc1775bd2950e588380551c2") or
            ("041b439dfcc363f0a05d1a2174c972c0a052b335d83cd92b7ac7aeaef65edefb", "a6e1b60d22696b1cb8d7342afa77991696ff974f01cf98b4de87bc53fa047c79") or
            ("9d9fb31feb686072d9c8ba416557b5dac7f42f0cc1decf9fe42444a212be1ce0", "91345dcc404d2954ea197046ec7fd78632d351d3605a421afbcadc1af0c555d1") or
            ("d3bc1e36de3eac8c746831efa1ea4546d26282cd80a398cba8aae3bd8a745e1a", "af0dbd0bac64669c8f15ee2dc47fba62c98cb67f5b52ffc535e44c85188e4354") or
            ("c0a1c2cbed0bf64ce1647fd40bd2028f69e1f9c35c424bf88f4a7e0cd21355c4", "61438cde039de6dbc80a168ee9b2e3d0a1820b163b0838b0dfd8714332f12aee") or
            ("862ed48e86a0e23f2e5ffa8202d519b8abb42d46dfbe2050bfc8b96b18ee2323", "f65996f169c49de3f4748cf634765a490c0f290ddc1775bd2950e588380551c2") or
            ("fe8f6c3fcb32c19551822a93379731ae90d306f44c3967d331aa944bfc610051", "a6e1b60d22696b1cb8d7342afa77991696ff974f01cf98b4de87bc53fa047c79") or
            ("6b5904b8dc2b4ba8560966f1b8a5f089e58ed3d7d895f1276deefad1a035a49c", "91345dcc404d2954ea197046ec7fd78632d351d3605a421afbcadc1af0c555d1") or
            ("918f31daff8ece9cc6adb3ac477d03d21936ffa76d2dd72020300e72444afce7", "b39e95059ec5435c1c12515c009f47fd94cc9011e0054770e4971e67ccdd8a54") or
            ("ca0b5227eb83e3fb994d8aa903025f3aed6eeba7d8841c62725260bd7b4ed4d0", "0caad4e4800f8c51a1c5e7b6d57526c98327fcb2e3eebe822d064eed0cbc50f0") or
            ("4fdaa72617f5154e244831aa8026f36efa036ede38f9120d11ae7b941cfd6876", "aeb16316e00af867bde53c3fa9c168245a527b1b98717bd25c3a860a2747ae21") or
            ("b8cad80d51b7dde067d82de45a495b5f96de897b9ece99d2881d5841929e3336", "157aea4ed6468dc4a5ee54549bd5e56b8a9681f8dff9ea5129c0477b27c83da6") or
            ("6ce68d89a1d0c5f8f1cdfcce9268e4a541ead8b2af608cb040fcc72030ba3dce", "d7c8a76134631d52fa7691e34434a865775e4051e67821c316703b19cf9853c0") or
            ("28940fbe2144863404cda0e1ed6e8a975f496378b490c1235ff400cc825fb9ef", "ba7e5e52214348eb25164f6bc5c9bf2b39e988d43e151f93d4e2348a51918107") or
            ("1e43bb2222c06f7db0418cbe4d7fe5ad590ad45fef31f8ab1829ca5f138a545b", "b5f44271b283a839189454b67bbd2c47404c0a8b74538e0d59ffa3d397d850ce") or
            ("63a1e8b7f9ac2b6922a1fe4a7709cd4f074e2867dee76a5bd73849ad835009e4", "b5f44271b283a839189454b67bbd2c47404c0a8b74538e0d59ffa3d397d850ce") or
            ("cae66a8bc4db9d9d361071aedea3a060be2f62d35f08c73a828a76fbe75099a5", "b5f44271b283a839189454b67bbd2c47404c0a8b74538e0d59ffa3d397d850ce") or
            ("3acf584f699dc15aee4b3db3b0aee07b98c162428816d2c0c776e99038d9f727", "654f0f5c726b650ec5b379f6fe56370370cbf064c8b4caf13b707b7d8dab2d6a") or
            ("effe502c407e328986f5da80d74eb26a491fefd61347f8ac1468fc695c65f67d", "c54e64b96f2fac3a89739391b8d42d2ff1d01c228b92617805de8ae369e01563") or
            ("c85201a776222aff2331ce8e8020635b31725d43c35c99d4c80e47619743e5a6", "8170ad46fc709085cef5ac09aece4101779f3ed1638c8bfc4d3a3fa67880c57d") or
            ("64d2edd9bdcce333f677afb74440e25f4e49b065d07b26f8e1a9507a58ad7c15", "c54e64b96f2fac3a89739391b8d42d2ff1d01c228b92617805de8ae369e01563") or
            ("cff89565a664d471cd8dd730326c60d886177a3ad2463fe096367438ef8ed0ae", "c54e64b96f2fac3a89739391b8d42d2ff1d01c228b92617805de8ae369e01563") or
            ("9b3f4e692382cc63bb985977203e4a5e081367bd3ee4011e2126035fe4b7ea11", "2a57ec119f8b555e0d691c644320ebccacda0c74ce38a5e1033239020dbe431e");

    static bool IsCapturedLevelNineteenDormantClock(byte[] data, byte[] actor, uint now,
        bool allowCapturedDownStairRoute = false)
    {
        bool capturedRouteClock = allowCapturedDownStairRoute && now is >= 0x0e11 and <= 0x101e &&
            (now - 0x0e11) % 0x19 == 0;
        if (Word(data, 0x0096) != 19 ||
            !capturedRouteClock && now is not (0x0d49 or 0x0d62 or 0x0d7b or 0x0d94 or 0x0dad or 0x0dc6 or 0x0ddf or 0x0df8 or 0x0e11) ||
            BinaryPrimitives.ReadUInt32LittleEndian(actor.AsSpan(14)) != now - 0x19)
            return false;
        string[] actors =
        [
            "0218490049002832086d0e000000300d0000020001ff2109ffff0000066d0000000006000061063b00a1",
            "0e796d006d00323200000e000000300d0000020002ff1736ffff0000246d000000000400044104000661",
            "0e774d004d00323200000e000000300d0000030003ff2b2bffff0000426d0000000004280062022a0181023800a1"
        ];
        return actors.Any(hex =>
        {
            byte[] expected = Convert.FromHexString(hex);
            return actor.Length == expected.Length && actor.AsSpan(0, 14).SequenceEqual(expected.AsSpan(0, 14)) &&
                actor.AsSpan(18).SequenceEqual(expected.AsSpan(18));
        });
    }

    internal static void AdvanceMonthlyCreatureHealth(byte[] data, ItemStore items)
    {
        if (Word(data, 0x4FD2) == 0) return;
        foreach (byte[] actor in ReadScheduledActors(data, items))
        {
            ushort health = Word(actor, 2), maximumHealth = Word(actor, 4);
            if (health < maximumHealth) ItemStore.Put(actor, 2, checked((ushort)(health + 1)));
        }
    }

    static byte[][] ReadScheduledActors(byte[] data, ItemStore items)
    {
        ushort listHandle = Word(data, 0x4FD2);
        if (listHandle == 0) throw new NotSupportedException("C2 item-use time has no recovered level-two creature roster.");
        byte[] list = items.Record(listHandle);
        if (list.Length < 4) throw new InvalidDataException("C2 actor list record is truncated.");
        ushort count = Word(list, 0), capacity = Word(list, 2);
        if (count > capacity || list.Length < 4 + count * 2)
            throw new NotSupportedException("C2 item-use time has an invalid level-two creature roster.");
        var actors = new byte[count][];
        for (int index = 0; index < count; index++) actors[index] = items.Record(Word(list, 4 + index * 2));
        return actors;
    }

    static string ReadStoryPage(NeImage image, ushort page)
    {
        var resources = image.Resources.Where(resource => resource.Type == "custom-260" && resource.Name == page.ToString()).ToArray();
        if (resources.Length != 1) throw new NotSupportedException($"C2 custom story page {page} is not uniquely recovered.");
        byte[] raw = image.Data(resources[0]);
        if (raw.Length < 2 || raw[0] != '#')
            throw new NotSupportedException($"C2 custom story page {page} uses an unrecovered native text path.");
        int end = Array.IndexOf(raw, (byte)'#', 1);
        if (end < 0 || raw.AsSpan(1, end - 1).Contains((byte)'%'))
            throw new NotSupportedException($"C2 custom story page {page} uses an unrecovered native text path.");
        var text = new System.Text.StringBuilder(end - 1);
        for (int offset = 1; offset < end;)
        {
            if (raw[offset] == '\r')
            {
                if (offset + 2 < end && raw[offset + 2] == '\r')
                {
                    text.Append((char)raw[offset + 2]);
                    text.Append((char)raw[offset + 3]);
                    offset += 4;
                }
                else
                {
                    text.Append(' ');
                    offset += 2;
                }
            }
            else text.Append((char)raw[offset++]);
        }
        return text.ToString();
    }

    static bool ResistanceSpellStateSupported(ReadOnlySpan<byte> data, int index)
    {
        ushort current = Word(data, 0x4F1E), currentType = Word(data, 0x4F20);
        bool noResistanceCounters = Word(data, 0x4A1E) == 0 && Word(data, 0x4A20) == 0 &&
            Word(data, 0x4A22) == 0 && Word(data, 0x4A24) == 0 && Word(data, 0x4A26) == 0;
        if (current == 0 && Word(data, 0x4DEC) == 0 && noResistanceCounters) return true;
        if (Word(data, 0x4DEC) != 0) return false;
        bool onlyFireCounter = Word(data, 0x4A1E) == 1 && Word(data, 0x4A20) == 0 &&
            Word(data, 0x4A22) == 0 && Word(data, 0x4A24) == 0 && Word(data, 0x4A26) == 0;
        bool matchingCurrent = index == 18 && current != 0 && currentType == 35 && onlyFireCounter;
        bool capturedFireThenCold = index == 19 && current != 0 && currentType == 35 &&
            onlyFireCounter;
        return matchingCurrent || capturedFireThenCold;
    }

    static ushort Word(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);
    static short SignedWord(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadInt16LittleEndian(data[offset..]);
}

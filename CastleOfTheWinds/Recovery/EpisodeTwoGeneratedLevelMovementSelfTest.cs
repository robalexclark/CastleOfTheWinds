using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class EpisodeTwoGeneratedLevelMovementSelfTest
{
    const string SourceHash = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e";
    const string FixtureHash = "304bca3c5d8dc48e98d70bdd510fd48ee0e7f6680622e0dfeeef464b44492d78";
    const string BaseFixtureHash = "0bcfc541387075b39b541c0de70ffa8c49e608f34818d314b0d9e2ac64573f42";
    const string Kind15FixtureHash = "975bb1b9b6d003d10e7a4277025e298eeceee5b76fd1ce94e6520aaa600f138a";
    const string Kind12FixtureHash = "5136b9fb68de0dc8e59c34a3f23d41c5ebfc91caae77acf7b728eb8a1a39cca7";
    const string TimeEffectTrapFixtureHash = "6c8bd90b4dc0d3cad7a5c58c12eff1941497f0f2fc9188fc49d4a7924b80846a";
    const string GeneratedSceneFixtureHash = "ee9c2d6ba84cf92ef543d11e386c39beb24fb15801dbe2ece56af029ea2df32c";
    const string ViewportFixtureHash = "fb78b48c599b25d780c500608ab0922dd227f4e6502149befe0329de9f5ef28e";
    const int NativeLevelFourStackStart = 0xABAE;
    const int NativeLevelFourStackEnd = 0xB006;

    public static void Run(NeImage[] games)
    {
        CheckGeneratedSceneInputs(games[1]);
        CheckGeneratedTerrainMosaics(games[1]);
        CheckGeneratedActorOverlay(games[1]);
        CheckGeneratedFloorContents(games[1]);
        CheckStoryPageTwelve(games[1]);
        MatchViewportScroll(games[1]);
        CheckLevelFiveSeedSearch(games[1]);
        CheckLevelFiveAlternateSeedStairRoute(games[1]);
        CheckLevelFiveSeedCorridorSearch(games[1]);
        CheckLevelFiveSeedCorridorAlt194Search(games[1]);
        CheckLevelFiveSeedFrontier(games[1], "search-entry-frontier", "a328555d2f4a93a866a6583711e03c3ab665381d916bff9d78258f4bdff2f6fa",
            "ac7bc741fd53ab843b4411dd9afe8fe27ad83f0a35529b490c505f19862b54b5",
            "a99cdc0ce75006bf7b7a60d43dc85055758e142c13b7baae5a1da2b0c13920e6",
            "fd61fbf5414aa372f74c1cca3266e4463e758c47ebebf214b12d1716e277dc1a", []);
        CheckLevelFiveSeedFrontier(games[1], "search-east-frontier", "cb6ec0a102ff64920bd73b736ba1ffdf4f3d53d47022a1951df1c946ada92e54",
            "e9fed306a18ba5d8589ac267b991378facd25351ccbe37c171cf09b250518268",
            "a328555d2f4a93a866a6583711e03c3ab665381d916bff9d78258f4bdff2f6fa",
            "ac7bc741fd53ab843b4411dd9afe8fe27ad83f0a35529b490c505f19862b54b5", []);
        CheckLevelFiveSeedFrontier(games[1], "search-southeast-frontier", "269a39d19028dea62a9ded82d9cf9e5086b8053d9da08c1445a94b256ce0dd2e",
            "051226ae3fae8053cff11bc6e8501a494efecd7b8addb8019958c2a9994b7bae",
            "cb6ec0a102ff64920bd73b736ba1ffdf4f3d53d47022a1951df1c946ada92e54",
            "e9fed306a18ba5d8589ac267b991378facd25351ccbe37c171cf09b250518268", []);
        CheckLevelFiveSeedFrontier(games[1], "search-southeast2-frontier", "c2cd4bebb8dd8f42f63dae8b304d8bc6a989563ef780ce6d7d8f5ee46ed013c3",
            "d5056efb7c1cfb99b425b2709cb0cd6f59032b551c58b549e9d0bd916065c558",
            "269a39d19028dea62a9ded82d9cf9e5086b8053d9da08c1445a94b256ce0dd2e",
            "051226ae3fae8053cff11bc6e8501a494efecd7b8addb8019958c2a9994b7bae", []);
        CheckLevelFiveSeedFrontier(games[1], "search-southeast3-frontier", "51bedd210434bd2eeda6f5dc25f880f691b776047e19d0a07cef9ad95fd64a63",
            "a568aee683bd97c50026ebafb3bd1317746b68cff28ddf37661908395bbf9552",
            "c2cd4bebb8dd8f42f63dae8b304d8bc6a989563ef780ce6d7d8f5ee46ed013c3",
            "d5056efb7c1cfb99b425b2709cb0cd6f59032b551c58b549e9d0bd916065c558", []);
        CheckLevelFiveSeedFrontier(games[1], "search-southeast4-frontier", "e07845aa46b517fd40e19f7e5d41d86dd07e05df8ec0c79a8630669e714e53c1",
            "084cf8230beacd603fd7629079cc876827ce5a60dbb1e9e8fe50ef4191729467",
            "51bedd210434bd2eeda6f5dc25f880f691b776047e19d0a07cef9ad95fd64a63",
            "a568aee683bd97c50026ebafb3bd1317746b68cff28ddf37661908395bbf9552", []);
        CheckLevelFiveSeedFrontier(games[1], "search-southeast5-frontier", "4f66507cd1c84d801905e116fecc44de0eb78537227381214a8485493c0ffd86",
            "cdc6bd76830d52ecb3ae9178b8affa0fe767b880971cbcdf0961f4aadd7a134f",
            "e07845aa46b517fd40e19f7e5d41d86dd07e05df8ec0c79a8630669e714e53c1",
            "084cf8230beacd603fd7629079cc876827ce5a60dbb1e9e8fe50ef4191729467", []);
        CheckLevelFiveSeedFrontier(games[1], "search-north-frontier", "55bc2851d1b9a7a9883f43e36a67e543e9ce0768cfa025a3ea308fc91729ace8",
            "ac2af42528ba17f21e0d9235ca965f6409ac27ca5cf6475f8560421f1478d7fe",
            "e07845aa46b517fd40e19f7e5d41d86dd07e05df8ec0c79a8630669e714e53c1",
            "084cf8230beacd603fd7629079cc876827ce5a60dbb1e9e8fe50ef4191729467", []);
        CheckLevelFiveSeedFrontier(games[1], "search-north2-frontier", "0fddc47e5789e3aa8eadf35ee6c76c7c3cdff7eac7d484346478bf499b687a45",
            "c313748eea08d2f6515ace0b17ea575aca1f7dac488dc0b8b849ed00c18f9a00",
            "55bc2851d1b9a7a9883f43e36a67e543e9ce0768cfa025a3ea308fc91729ace8",
            "ac2af42528ba17f21e0d9235ca965f6409ac27ca5cf6475f8560421f1478d7fe", []);
        CheckLevelFiveSeedFrontier(games[1], "search-north3-frontier", "d2f1d65ea66adc9e14e441b75cde78697a4fd2dcaf41ae6504d93ddd9a36f2f1",
            "76f8b1b2680e411d7cd04efca7c77a8802ca67979d242577e7d6f7d86e793b25",
            "0fddc47e5789e3aa8eadf35ee6c76c7c3cdff7eac7d484346478bf499b687a45",
            "c313748eea08d2f6515ace0b17ea575aca1f7dac488dc0b8b849ed00c18f9a00", []);
        CheckLevelFiveSeedFrontier(games[1], "search-north4-frontier", "bc2072934e5878027ff22cc3273730e0b3122815bcafa38d0c0dd776070ea4c0",
            "cbccb165d5cdedc4b696aa5c22bb7c1ddcccd3772e31b7147b7bf7597e90a970",
            "d2f1d65ea66adc9e14e441b75cde78697a4fd2dcaf41ae6504d93ddd9a36f2f1",
            "76f8b1b2680e411d7cd04efca7c77a8802ca67979d242577e7d6f7d86e793b25", []);
        CheckLevelFiveSeedFrontier(games[1], "search-north5-frontier", "3edd08a94809469023dd62eb5d8cc64ef19851fa77ac6de8a342803b7a156585",
            "aaf1194993f42650b12e6f3a02938d5f4ead5f230f1b530fe992f7f0501c7401",
            "bc2072934e5878027ff22cc3273730e0b3122815bcafa38d0c0dd776070ea4c0",
            "cbccb165d5cdedc4b696aa5c22bb7c1ddcccd3772e31b7147b7bf7597e90a970", []);
        CheckLevelFiveSeedFrontier(games[1], "search-north6-frontier", "940791a38c45c83e9cb5cb921000741ce7a22692eac97008bf5387a84d6e06c9",
            "bf273d237c173b7f3f4e65db6722be739da4dd6fa954777e4733abd6525fe0db",
            "3edd08a94809469023dd62eb5d8cc64ef19851fa77ac6de8a342803b7a156585",
            "aaf1194993f42650b12e6f3a02938d5f4ead5f230f1b530fe992f7f0501c7401", []);
        CheckLevelFiveSeedFrontier(games[1], "search-north7-frontier", "e13ed1e43d1f9f1894ca1f21b605d152e3126846d7a97c393b92817e376d9934",
            "9cb710f9c8b9f8c7bb3e0e68fc32f9212ecba365584f800a7135b6be5cd4db23",
            "940791a38c45c83e9cb5cb921000741ce7a22692eac97008bf5387a84d6e06c9",
            "bf273d237c173b7f3f4e65db6722be739da4dd6fa954777e4733abd6525fe0db", []);
        CheckLevelFiveSeedFrontier(games[1], "search-north8-frontier", "b27fd6a05749e73ff0ed6c59eb85becc97e58bb844d9bedfcd2e5955bcc48948",
            "890d09b2c3a151a13471d355c5bf97ccb3291d6d8df792c62c5430163aa009ff",
            "e13ed1e43d1f9f1894ca1f21b605d152e3126846d7a97c393b92817e376d9934",
            "9cb710f9c8b9f8c7bb3e0e68fc32f9212ecba365584f800a7135b6be5cd4db23", []);
        CheckLevelFiveSeedFrontier(games[1], "search-room-frontier", "78bf9ba0d807e2f309df311f25d4897c1000235598a96fcf68c746fd15e40eda",
            "a6d068cfbf7b8b2e5a2e318689f248f677ca5657e511f7188931fe6db61acf68",
            "4f66507cd1c84d801905e116fecc44de0eb78537227381214a8485493c0ffd86",
            "cdc6bd76830d52ecb3ae9178b8affa0fe767b880971cbcdf0961f4aadd7a134f", []);
        CheckLevelFiveSeedFrontier(games[1], "search-room-east-frontier", "f65ba562c559f6d4daa29252408022c79bc62ced570d7f89fc9f83bfb07a73c5",
            "fcdae0bdd709298de7ff8caf7789c2318420edf729bdc94b4a231fdf35513086",
            "78bf9ba0d807e2f309df311f25d4897c1000235598a96fcf68c746fd15e40eda",
            "a6d068cfbf7b8b2e5a2e318689f248f677ca5657e511f7188931fe6db61acf68", []);
        CheckLevelFiveSeedFrontier(games[1], "search-room-south-frontier", "61331f71341b922e470f5b148f15b62d5ddecd6a80a11aa80c9883c8daf2ec16",
            "e52f5b5902e640aaa46571accde7968e2981bbcae239e1d44abedd39e5bc11f6",
            "f65ba562c559f6d4daa29252408022c79bc62ced570d7f89fc9f83bfb07a73c5",
            "fcdae0bdd709298de7ff8caf7789c2318420edf729bdc94b4a231fdf35513086", []);
        CheckLevelFiveSeedFrontier(games[1], "search-room-east2-frontier", "6e503330e57945a62cbd46b0b4703ee524e680d961628550a673cfd0f52dddea",
            "aa390d5fde064e439466ef2c065a5c400a7f61eb52b318be3e1bbd6068b26df0",
            "61331f71341b922e470f5b148f15b62d5ddecd6a80a11aa80c9883c8daf2ec16",
            "e52f5b5902e640aaa46571accde7968e2981bbcae239e1d44abedd39e5bc11f6", []);
        CheckLevelFiveSeedFrontier(games[1], "search-room-east3-frontier", "9f983f38450f2e15fc6eeb84f2a19bebfcd8462d252819be1ebcc1389c989468",
            "5e17aae6690ce442076860f27b07e8f5cff1fb0513597c4c1b1b93cda115aea9",
            "6e503330e57945a62cbd46b0b4703ee524e680d961628550a673cfd0f52dddea",
            "aa390d5fde064e439466ef2c065a5c400a7f61eb52b318be3e1bbd6068b26df0", []);
        CheckLevelFiveSeedFrontier(games[1], "search-room-east4-frontier", "97099441588a359304525fed8ae9e4e012a4deda5fadd9399c6d209d1f359cde",
            "702010e8ba668a5f77bad0d879e792108b89af99b8b10f74182198f15b52a3cd",
            "9f983f38450f2e15fc6eeb84f2a19bebfcd8462d252819be1ebcc1389c989468",
            "5e17aae6690ce442076860f27b07e8f5cff1fb0513597c4c1b1b93cda115aea9", []);
        CheckLevelFiveSeedFrontier(games[1], "search-room-east5-frontier", "12fa73f0a4035e2e68920756781d111361ca157d42e5bef13b07e759534aac2d",
            "a4ddd59ec5fccb82e339824527d0e6262f78c5278cca14069f9ddd5ec3d7fd5b",
            "97099441588a359304525fed8ae9e4e012a4deda5fadd9399c6d209d1f359cde",
            "702010e8ba668a5f77bad0d879e792108b89af99b8b10f74182198f15b52a3cd", []);
        CheckLevelFiveSeedFrontier(games[1], "search-room-east6-frontier", "cda300c4711312e3402a6bda06a1c458fb91430fa36b6bf5c9453ffaa18a6f23",
            "d147394c82c7cb0888111b1c58b556b9c796c914f9b081d0a196e095de641615",
            "12fa73f0a4035e2e68920756781d111361ca157d42e5bef13b07e759534aac2d",
            "a4ddd59ec5fccb82e339824527d0e6262f78c5278cca14069f9ddd5ec3d7fd5b", []);
        CheckLevelFiveSeedFrontier(games[1], "search-room-east7-frontier", "8aa20f6e223a4f4db8ac3a38c48df7793d302677eb0adc13b3ea210738c9d54f",
            "20983df3a675e1adaf782c5d85f00dae79a1ce925e6b4870ba9f04770e58883c",
            "cda300c4711312e3402a6bda06a1c458fb91430fa36b6bf5c9453ffaa18a6f23",
            "d147394c82c7cb0888111b1c58b556b9c796c914f9b081d0a196e095de641615", []);
        CheckLevelFiveSeedFrontier(games[1], "search-room-east8-frontier", "a9450a9b21a9f03d03ab9e89dfe7e8f33f4f6f51a869940d0b50442071277a84",
            "50b413e97d72f2ba83a6290acb6fb9f165e899cf5d1ac3d5dfa2c842450d1b7e",
            "8aa20f6e223a4f4db8ac3a38c48df7793d302677eb0adc13b3ea210738c9d54f",
            "20983df3a675e1adaf782c5d85f00dae79a1ce925e6b4870ba9f04770e58883c", []);
        CheckLevelFiveSeedFrontier(games[1], "search-room-east9-frontier", "24d9e5b8dce5c93d31aa8ed8bd34e04b97c32a97014ef85a905a4b67b5e30e7b",
            "20b1bd73f309cd8fac06e87a40be97427fc6e82a5ae9059e4fdb63a3e1d2fa20",
            "a9450a9b21a9f03d03ab9e89dfe7e8f33f4f6f51a869940d0b50442071277a84",
            "50b413e97d72f2ba83a6290acb6fb9f165e899cf5d1ac3d5dfa2c842450d1b7e", []);
        CheckLevelFiveSeedFrontier(games[1], "search-room-east10-frontier", "8f425d2ce572a58035d4977a1cbe33a6438ea9dd80784f955883d33f3bd509bf",
            "7ac2ed1452a2aea4ab0eb4e2aa42c61573c7bf4cd6d5e18354db3f79649defdd",
            "24d9e5b8dce5c93d31aa8ed8bd34e04b97c32a97014ef85a905a4b67b5e30e7b",
            "20b1bd73f309cd8fac06e87a40be97427fc6e82a5ae9059e4fdb63a3e1d2fa20", []);
        CheckLevelFiveSeedFrontier(games[1], "search-room-northeast-frontier", "f49330911cb4a9a7fcbe12c7589452739a2b22dcb8ce358e5b58888f0d597940",
            "fabfca93889795f611ef0992274b13be8544eb5c1d200bc744889f395b4d50b4",
            "8f425d2ce572a58035d4977a1cbe33a6438ea9dd80784f955883d33f3bd509bf",
            "7ac2ed1452a2aea4ab0eb4e2aa42c61573c7bf4cd6d5e18354db3f79649defdd", []);
        CheckLevelFiveSeedFrontier(games[1], "search-room-east11-frontier", "07501d5e0ab11edb19c6b21f8193174441f6eba8195db409c618a12d592caab6",
            "25db42ab1f40069d7599698c3c099830fd3eb5719e784186b3dffd10c5f253b1",
            "f49330911cb4a9a7fcbe12c7589452739a2b22dcb8ce358e5b58888f0d597940",
            "fabfca93889795f611ef0992274b13be8544eb5c1d200bc744889f395b4d50b4", []);
        CheckLevelFiveSeedFrontier(games[1], "search-corridor1-frontier", "1af27358167c6a73880733e3d6478015404f91c1674c7674dbf9a80c6807356a",
            "bce8c6549af0b55babded3146a025c5b53dfd7c3f8dd5782a4a9167f899091c3",
            "07501d5e0ab11edb19c6b21f8193174441f6eba8195db409c618a12d592caab6",
            "25db42ab1f40069d7599698c3c099830fd3eb5719e784186b3dffd10c5f253b1", []);
        CheckLevelFiveSeedFrontier(games[1], "search-corridor2-frontier", "8771c0e6b33f8e23929f55ecf71e73d0ecb3322746e1d6e2f67b898ad0455fa5",
            "045822c0d3785d64f878d58a3fd8a971767221714c2efc0150b69b44a2cff04f",
            "1af27358167c6a73880733e3d6478015404f91c1674c7674dbf9a80c6807356a",
            "bce8c6549af0b55babded3146a025c5b53dfd7c3f8dd5782a4a9167f899091c3", []);
        CheckLevelFiveSeedFrontier(games[1], "search-corridor3-frontier", "c6ac646638349c2d1335dac3a5b32c8f45fd0ff8ace905aa0d403b558e3fb5dc",
            "e075234e6acf379330483aa8ea902e241ce713eaa8a1094f41fa30b4aac34e40",
            "8771c0e6b33f8e23929f55ecf71e73d0ecb3322746e1d6e2f67b898ad0455fa5",
            "045822c0d3785d64f878d58a3fd8a971767221714c2efc0150b69b44a2cff04f", []);
        CheckLevelFiveSeedFrontier(games[1], "search-corridor4-frontier", "1adb47aa4cb44c3a21ddb4c9be1b573ea3c184169506155eebc741bd3723d38d",
            "a113968252cc678d7a1e4c0a4d6813bed85266b3deba7d86c2d3ef05bf961356",
            "c6ac646638349c2d1335dac3a5b32c8f45fd0ff8ace905aa0d403b558e3fb5dc",
            "e075234e6acf379330483aa8ea902e241ce713eaa8a1094f41fa30b4aac34e40", []);
        CheckLevelFiveSeedFrontier(games[1], "search-corridor5-frontier", "3f9e2384d8effd3388525b4bb7a099237183daa1bd46e5ae4f6654bf99aa7b88",
            "4645f8266d513a99c2c5e94c639f7e531833c6e7312df22423e01b9e051ba01f",
            "1adb47aa4cb44c3a21ddb4c9be1b573ea3c184169506155eebc741bd3723d38d",
            "a113968252cc678d7a1e4c0a4d6813bed85266b3deba7d86c2d3ef05bf961356", []);
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt-frontier", "6f96d023f58518e7dd19256e8c33d5cd9dff34ae708578ec495b4be50e3867e1",
            "d20f99bce3412eb6d0835a9d436cdb82578a6a5cf63e831af489c424c2ccbd5a",
            "3f9e2384d8effd3388525b4bb7a099237183daa1bd46e5ae4f6654bf99aa7b88",
            "4645f8266d513a99c2c5e94c639f7e531833c6e7312df22423e01b9e051ba01f", []);
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt2-frontier", "8d5ad3b78c4aa1a0d6a0889aef35420713276fc390abd7b5fa0fe15ef1f0c681",
            "2c33ba098ae9c35f599324d8f5e7953d0f7ef3644002509eec4fa4a80819e898",
            "6f96d023f58518e7dd19256e8c33d5cd9dff34ae708578ec495b4be50e3867e1",
            "d20f99bce3412eb6d0835a9d436cdb82578a6a5cf63e831af489c424c2ccbd5a", []);
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt3-frontier", "d7ab86c9d81ce0d6ccdb00ddedaf5888c94077a77a274b162dfdd7213ead3988",
            "b10ee051cee49fee47cb5d9ac8926b3dd109ba289721d0376f2718a3969601b7",
            "8d5ad3b78c4aa1a0d6a0889aef35420713276fc390abd7b5fa0fe15ef1f0c681",
            "2c33ba098ae9c35f599324d8f5e7953d0f7ef3644002509eec4fa4a80819e898", []);
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt4-frontier", "43bdfc23a4a91435d701a48a55203d0dbc9f52c6575248461b6b971e20f8b04e",
            "d1eb1509f3c6af1c72306d72b37aec26d94dae02a558a86bb8190148d95e4adc",
            "d7ab86c9d81ce0d6ccdb00ddedaf5888c94077a77a274b162dfdd7213ead3988",
            "b10ee051cee49fee47cb5d9ac8926b3dd109ba289721d0376f2718a3969601b7", []);
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt5-frontier", "573fbbd8b8172bad5c9fa15207275f9dae68cb1941615b2afe59da40a3e17b76",
            "dfb773d6b3b8fa557cd7371286025db30ce3ad0e7269d19e6dc364ac1cc98975",
            "43bdfc23a4a91435d701a48a55203d0dbc9f52c6575248461b6b971e20f8b04e",
            "d1eb1509f3c6af1c72306d72b37aec26d94dae02a558a86bb8190148d95e4adc", []);
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt6-frontier", "76480be6c59504a890477a3bcfe8a369a2eb3b924d68e368b24d419eb6cc5f21",
            "1e3a3f953c92084dcfcf925af30efb1c34395285fbd2d730f5bc9e6c70d004af",
            "573fbbd8b8172bad5c9fa15207275f9dae68cb1941615b2afe59da40a3e17b76",
            "dfb773d6b3b8fa557cd7371286025db30ce3ad0e7269d19e6dc364ac1cc98975", []);
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt7-frontier", "d3e4d05e7d6b494699305c16a3d0f89bd7f388887b137a219f8c1ee15c959cc8",
            "67821634ff8cd2d6bfa4dacbaf6a187121c8a263115df1e834fbab0718f371f5",
            "76480be6c59504a890477a3bcfe8a369a2eb3b924d68e368b24d419eb6cc5f21",
            "1e3a3f953c92084dcfcf925af30efb1c34395285fbd2d730f5bc9e6c70d004af", []);
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt8-frontier", "5afd04e4167ef2227416e29198902a37b1fa686d3711a82fb061913b2af4806e",
            "892dad6c15ef489e8b56f829681d8994f4a0658706fa889a8e7b8d9c2717bdb6",
            "d3e4d05e7d6b494699305c16a3d0f89bd7f388887b137a219f8c1ee15c959cc8",
            "67821634ff8cd2d6bfa4dacbaf6a187121c8a263115df1e834fbab0718f371f5", []);
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt9-frontier", "9fd19104d11111e831dd9f149cf79d11f5d045aea6a73ba5c3658f7c25e7c920",
            "e0c9db85d9939eb14004de92f23ddd6fe8f1e7f9a86a419508558027c93be41b",
            "5afd04e4167ef2227416e29198902a37b1fa686d3711a82fb061913b2af4806e",
            "892dad6c15ef489e8b56f829681d8994f4a0658706fa889a8e7b8d9c2717bdb6", []);
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt10-frontier", "276deeae627ac43d096ec758a98fe11bae5369e5f4adfa4e278801dfdd98b850",
            "7e0ce548780b31a29887f1bfb0cc0fce8ca122c3b036ecf34f8737db3cff0565",
            "9fd19104d11111e831dd9f149cf79d11f5d045aea6a73ba5c3658f7c25e7c920",
            "e0c9db85d9939eb14004de92f23ddd6fe8f1e7f9a86a419508558027c93be41b", []);
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt11-frontier", "b7f7b2eb93c88da4c5bce89021b5d0af65535f6f91fe7d59b27a06441be5c726",
            "ce00041f9b244c348af25174a3dcfd0c99744adff0d1db12b1b60a3187de570d",
            "276deeae627ac43d096ec758a98fe11bae5369e5f4adfa4e278801dfdd98b850",
            "7e0ce548780b31a29887f1bfb0cc0fce8ca122c3b036ecf34f8737db3cff0565", []);
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt12-frontier", "95da7b09668c07ca6acc89e3650d0a81517cffe818cce8c19784dc21cfb69516",
            "927e8f234c90804f47bd0ed71ac223bfc435ba4c9bc7a20bf5a955516c821eb2",
            "b7f7b2eb93c88da4c5bce89021b5d0af65535f6f91fe7d59b27a06441be5c726",
            "ce00041f9b244c348af25174a3dcfd0c99744adff0d1db12b1b60a3187de570d", []);
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt13-frontier", "bd0534fc7e338e64d81deb2077fa5abbf304c049b039bf163015736924b3a80c",
            "5dfe66c82bf8852492949bcf79761715677c289ba60b8f563eecc15478e081b0",
            "3f9e2384d8effd3388525b4bb7a099237183daa1bd46e5ae4f6654bf99aa7b88",
            "4645f8266d513a99c2c5e94c639f7e531833c6e7312df22423e01b9e051ba01f", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt14-frontier", "d81f8e26b866d7f702ec8e61718b039dba7908072284834a22895bc19448e88a",
            "a77161dbe6cbaafac3174108583975951dca003623f6742fc6e3f093eee4e5f1",
            "bd0534fc7e338e64d81deb2077fa5abbf304c049b039bf163015736924b3a80c",
            "5dfe66c82bf8852492949bcf79761715677c289ba60b8f563eecc15478e081b0", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt15-frontier", "a0b4bc3368e77dcb7081efe58df153226bbf8684b9e02b0f63f623880f78b097",
            "86f66c963c75a237d467ba96cee67bb4976f9af38bdaa8d1628f86a818320df4",
            "d81f8e26b866d7f702ec8e61718b039dba7908072284834a22895bc19448e88a",
            "a77161dbe6cbaafac3174108583975951dca003623f6742fc6e3f093eee4e5f1", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt16-frontier", "54417d4265072139a4dd0ab8f135bd1f9cb5a8bf5fbd849afaf43f57048ce932",
            "35d5756f570e8fc4e6f28d207af87370a45a7b915343224fc21502b9385c6bfc",
            "a0b4bc3368e77dcb7081efe58df153226bbf8684b9e02b0f63f623880f78b097",
            "86f66c963c75a237d467ba96cee67bb4976f9af38bdaa8d1628f86a818320df4", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt17-frontier", "b86e10a55d69fc9b4f689771339689be42355f140105704ac0201c8f96ec92e5",
            "e57f57788ccc8ab64b62b065baa1be10986f60cf57c02d5d1028821673fd0e1e",
            "54417d4265072139a4dd0ab8f135bd1f9cb5a8bf5fbd849afaf43f57048ce932",
            "35d5756f570e8fc4e6f28d207af87370a45a7b915343224fc21502b9385c6bfc", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt18-frontier", "281fd6f5dfe565002e22ddf909dff0301159668b8798fcc7ec183ebef3d64af6",
            "fd8fdf8e5d4b531106c75b75e448f43d99cafd271b0d8efcb91caa149b878560",
            "b86e10a55d69fc9b4f689771339689be42355f140105704ac0201c8f96ec92e5",
            "e57f57788ccc8ab64b62b065baa1be10986f60cf57c02d5d1028821673fd0e1e", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt19-frontier", "efc9320e09e08e6748900c714951b88ab8af4a5aeba87b0871e3b6996bdd1653",
            "f13ca60f5790be704b8d507903c57c41a4db9c2ae8482222fd5ed813a164e32a",
            "281fd6f5dfe565002e22ddf909dff0301159668b8798fcc7ec183ebef3d64af6",
            "fd8fdf8e5d4b531106c75b75e448f43d99cafd271b0d8efcb91caa149b878560", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt20-frontier", "d0c96e9b0605738e77c6ffbfc33404759c6fd44a91d44ae1d484956b0785963e",
            "2a644b5c9a87968034affa41ed664d73607aab7fc197f5386a3b30c90d3d2807", "efc9320e09e08e6748900c714951b88ab8af4a5aeba87b0871e3b6996bdd1653",
            "f13ca60f5790be704b8d507903c57c41a4db9c2ae8482222fd5ed813a164e32a", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt21-frontier", "9bfd8e740d724e55901b9ab225fe2292235b1968c3900233c6ee91d537150162",
            "f246c03a4d7ca14f315d589a99b81868736c2d91290348abaea84002738808a7", "d0c96e9b0605738e77c6ffbfc33404759c6fd44a91d44ae1d484956b0785963e",
            "2a644b5c9a87968034affa41ed664d73607aab7fc197f5386a3b30c90d3d2807", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt22-frontier", "68a45a8a622c1a6fbc2fa1b43acbdf37d0606e7f7171b6738a9d649d10ca3dd9",
            "308d9e91135ebc94ac356f1bc55ea86ac32c0a7e5ac186e791ad4373cdf1b529", "9bfd8e740d724e55901b9ab225fe2292235b1968c3900233c6ee91d537150162",
            "f246c03a4d7ca14f315d589a99b81868736c2d91290348abaea84002738808a7", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt23-frontier", "0dcb3d4f5edefed6fd7bea5fcc56bd96612bb149054d64c61617ab968ee406a0",
            "2f29499acf042a24d28e4c5fee3a0a4325638167c7253a82ea4b28a85a0ba71f", "68a45a8a622c1a6fbc2fa1b43acbdf37d0606e7f7171b6738a9d649d10ca3dd9",
            "308d9e91135ebc94ac356f1bc55ea86ac32c0a7e5ac186e791ad4373cdf1b529", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt24-frontier", "76bc4c8452ef3a739edd88684aae1a7f4b2bb449364923b2ae006232203ff04c",
            "31ff247e8b267f359e810a081d6d1638ca9a1c525da4b569a88aee9a3982b27a", "0dcb3d4f5edefed6fd7bea5fcc56bd96612bb149054d64c61617ab968ee406a0",
            "2f29499acf042a24d28e4c5fee3a0a4325638167c7253a82ea4b28a85a0ba71f", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt25-frontier", "4d345302adf25c3e00e655df615136972bfab21078e68f7fcd71b09e67f7e641",
            "e5cb9290ea3de27532aedad395389ff1b68f9040961131a44938ff0e2ab15f00", "76bc4c8452ef3a739edd88684aae1a7f4b2bb449364923b2ae006232203ff04c",
            "31ff247e8b267f359e810a081d6d1638ca9a1c525da4b569a88aee9a3982b27a", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt26-frontier", "ff85eb6c35edd57b928f010c306ba45646b442c03165ae28855393c77a332fe9",
            "1d89c431f2a3e62dbf6c68bd05aa7b20a378ed531492289db20749875180da5c", "4d345302adf25c3e00e655df615136972bfab21078e68f7fcd71b09e67f7e641",
            "e5cb9290ea3de27532aedad395389ff1b68f9040961131a44938ff0e2ab15f00", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt27-frontier", "2c99565855238b651c3164071065dca436803b024ab00dbb8cca0ee0a5c0fdcf",
            "d370606d8607a637fca5f5f5871b8ebf30d02cc66264d38cfb3ed4712cac9975", "ff85eb6c35edd57b928f010c306ba45646b442c03165ae28855393c77a332fe9",
            "1d89c431f2a3e62dbf6c68bd05aa7b20a378ed531492289db20749875180da5c", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt28-frontier", "a79a45a8e37279a770ee6a2cc01c9d14188532f92d1522738d5b7d406381b202",
            "836a6abd5066b472961fe6e36bd3341607149b0086fff45104bf1341de334479", "2c99565855238b651c3164071065dca436803b024ab00dbb8cca0ee0a5c0fdcf",
            "d370606d8607a637fca5f5f5871b8ebf30d02cc66264d38cfb3ed4712cac9975", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt29-frontier", "b93d13269766a2700abba69ac49eb96d06edff26e2d3a8078de86cf8755c1eb8",
            "67a35beb04c132f9d2837015695790132afc0c9b21360f0d4aea55c48a9edbe1", "a79a45a8e37279a770ee6a2cc01c9d14188532f92d1522738d5b7d406381b202",
            "836a6abd5066b472961fe6e36bd3341607149b0086fff45104bf1341de334479", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt30-frontier", "845351db6b8ddd6a7285efd0964192da005a37f878229c4be78a2cade5e3df61",
            "533047e45b3a914b7bbfed8679aeb67db6554a646b18eee024da033859b1e538", "b93d13269766a2700abba69ac49eb96d06edff26e2d3a8078de86cf8755c1eb8",
            "67a35beb04c132f9d2837015695790132afc0c9b21360f0d4aea55c48a9edbe1", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt31-frontier", "6c15a68f2c96dbe5fe2653da04af743fba28a8566da329b94744291fd43d0cca",
            "f4f1139e7616f927d568320cf8ff3d5001a253751421d38977b1339214e7ae2e", "845351db6b8ddd6a7285efd0964192da005a37f878229c4be78a2cade5e3df61",
            "533047e45b3a914b7bbfed8679aeb67db6554a646b18eee024da033859b1e538", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt32-frontier", "73b51204e0c33328e4a909b50a6d7edd774272bfc7311c13147d5c8d0e59060c",
            "a2028e306406cad8e7b4e63bb3b51f1f2fe85fd45cfbe61f79ea4c1f20c0e370", "6c15a68f2c96dbe5fe2653da04af743fba28a8566da329b94744291fd43d0cca",
            "f4f1139e7616f927d568320cf8ff3d5001a253751421d38977b1339214e7ae2e", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt33-frontier", "e82072a5c978673a4668baf23eb2202746c9db7cbbe1832df4fe2cd0c5011b27",
            "9abe05efa12b0dbb78fd9608e3e0fe38cbb2de069c1fce67c63f28cef58bf1fb", "73b51204e0c33328e4a909b50a6d7edd774272bfc7311c13147d5c8d0e59060c",
            "a2028e306406cad8e7b4e63bb3b51f1f2fe85fd45cfbe61f79ea4c1f20c0e370", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt34-frontier", "6b8b5a16ff188fbdbb688bad0cfc9a5fbe6a97f6252d7d68973cd7eaffa30f41",
            "a5d3ad321982aa63c7f67fc0c8605d7389d1c5b7eecf2b5d1d96f6406e45f94f", "e82072a5c978673a4668baf23eb2202746c9db7cbbe1832df4fe2cd0c5011b27",
            "9abe05efa12b0dbb78fd9608e3e0fe38cbb2de069c1fce67c63f28cef58bf1fb", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt35-frontier", "fc36f44ac9eb1f08918a43b707652e53c726b87c2f52867b9f9c953da8d40c1f",
            "7d1a6b55339e6f8858f23747ec2b702292278731fcfba2ef25c6da9636521c41", "6b8b5a16ff188fbdbb688bad0cfc9a5fbe6a97f6252d7d68973cd7eaffa30f41",
            "a5d3ad321982aa63c7f67fc0c8605d7389d1c5b7eecf2b5d1d96f6406e45f94f", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt36-frontier", "feb431148d9d49b022092d62c262a150546f0a01969ec547e3c18b54ef965483",
            "fc380d84ae5d3926710a85dd602492f4fd6f80d9e48099e2d36e9fca4477e0b1", "fc36f44ac9eb1f08918a43b707652e53c726b87c2f52867b9f9c953da8d40c1f",
            "7d1a6b55339e6f8858f23747ec2b702292278731fcfba2ef25c6da9636521c41", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt37-frontier", "51b974581c25e56aef1a76f39f4b18fe4c614f3e9659aad427df9313ed773564",
            "6a9f8b312d9a1e32fe698440bfc2ec2bce4d69625ed46ea92866d81b2b69ec8c", "feb431148d9d49b022092d62c262a150546f0a01969ec547e3c18b54ef965483",
            "fc380d84ae5d3926710a85dd602492f4fd6f80d9e48099e2d36e9fca4477e0b1", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt38-frontier", "6a5535c6291f1ddeba640f75f3d51ed3748ab0a2db5e17329627be763dcf33a7",
            "1a497f8e7f3dfc94978870723e7275b37d841b728f9d9d32b3dd003cc573cdb0", "51b974581c25e56aef1a76f39f4b18fe4c614f3e9659aad427df9313ed773564",
            "6a9f8b312d9a1e32fe698440bfc2ec2bce4d69625ed46ea92866d81b2b69ec8c", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt39-frontier", "85354506fad47fc1df2e23e23eb9f4d85fca2c990ce4114d54d89024d98c5188",
            "bc4a4240012946f57e95f9f65808e6c146bd58f145b902d21ef0ba8b3035382a", "6a5535c6291f1ddeba640f75f3d51ed3748ab0a2db5e17329627be763dcf33a7",
            "1a497f8e7f3dfc94978870723e7275b37d841b728f9d9d32b3dd003cc573cdb0", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt40-frontier", "6c4697511c102a6114909466947620703dfea5ed327307437cf5bf34bbb26c8e",
            "4aae85727ad48144c76858c64decd0e5aec6f4d3913282e3f328ed3aa3410d3e", "85354506fad47fc1df2e23e23eb9f4d85fca2c990ce4114d54d89024d98c5188",
            "bc4a4240012946f57e95f9f65808e6c146bd58f145b902d21ef0ba8b3035382a", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt41-frontier", "070854037cdb1dd306011761b640da0b8ff27b0832606a00dd4c38235540ee29",
            "f44c03ee636ac5b37fe89daa20ec1685a3cae97e61307c5fa3657f15d16ff0b4", "6c4697511c102a6114909466947620703dfea5ed327307437cf5bf34bbb26c8e",
            "4aae85727ad48144c76858c64decd0e5aec6f4d3913282e3f328ed3aa3410d3e", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt42-frontier", "474339fa4fd0ec90d41f1a0392ac142d5f745b1656080dc11a5ac90310300f56",
            "01c8c862bb3ede812d5098f33ffacb36e88d21f30275a70fe5f0519412360921", "070854037cdb1dd306011761b640da0b8ff27b0832606a00dd4c38235540ee29",
            "f44c03ee636ac5b37fe89daa20ec1685a3cae97e61307c5fa3657f15d16ff0b4", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt43-frontier", "ee273d77872ad2f55582b6a43abd6ddf74ffd5ba013867b04630dfdd321bee57",
            "61b946efd1a5d450c3abdb2eb8291399c85fb567e0ae3d02851c384a126ec6c0", "474339fa4fd0ec90d41f1a0392ac142d5f745b1656080dc11a5ac90310300f56",
            "01c8c862bb3ede812d5098f33ffacb36e88d21f30275a70fe5f0519412360921", [], "20261029");
        CheckLevelFiveSeedCorridorAlt43Search(games[1]);
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt44-frontier", "230e4333c1a0418b7dd294c6aad7a4297b0027e4ebf54ae4538924b40e7fedb8",
            "5fc6eb53233f147903f9b032acac753224815ef64c1a4d21b8be9d215804e30d", "f015c65ed6d6c5ccdac435ea490daa4ce159ee451bc4fa739ba3f43f183672ba",
            "2e3c6a86408413a3cd76eb1fc99535985a03654c499ba47cc9d18f6470faf27f", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt45-frontier", "4114f45c29c2dd1533dcb430e9d8e16a1aeba4832680337c57b4a92f3db0e9ec",
            "ac88db536fda015d9fab72bc928978c3b7b01bff06134c3d526c1d3ac55fea58", "230e4333c1a0418b7dd294c6aad7a4297b0027e4ebf54ae4538924b40e7fedb8",
            "5fc6eb53233f147903f9b032acac753224815ef64c1a4d21b8be9d215804e30d", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt46-frontier", "435a0ed1818a5f099fc2c0f236caeae21975c6017d51c1540315f1c87bf90da8",
            "a42b81f2955eeb4dd5a743db02eeee9f15ea2323dec550bad34a6e916f2e7949", "4114f45c29c2dd1533dcb430e9d8e16a1aeba4832680337c57b4a92f3db0e9ec",
            "ac88db536fda015d9fab72bc928978c3b7b01bff06134c3d526c1d3ac55fea58", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt47-frontier", "27b158b584370ca9059883e8299ad18087d932bc534adad4187ce59ebbc2eba3",
            "e7dd59ff188f27a1c0f03caee238f2b5811c78ca7467435aa6bc43efe12104a6", "435a0ed1818a5f099fc2c0f236caeae21975c6017d51c1540315f1c87bf90da8",
            "a42b81f2955eeb4dd5a743db02eeee9f15ea2323dec550bad34a6e916f2e7949", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt48-frontier", "fcc368a43016773c0145dd8bb9c28306ef9b2aadcea589900d6936dcb6986735",
            "ed94ebccedf1ce4cd743fa5e84da3074b503a49ea88c087ed301d836a4a1efbe", "27b158b584370ca9059883e8299ad18087d932bc534adad4187ce59ebbc2eba3",
            "e7dd59ff188f27a1c0f03caee238f2b5811c78ca7467435aa6bc43efe12104a6", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt49-frontier", "21c05aee7331964f1f116435dc237ea0b45fd05be026d6a15bfdaf3d03474db8",
            "784d03a2f175accffa6fdd27037db5719d4cea6d437f35ac64579c0b937bd4f0", "fcc368a43016773c0145dd8bb9c28306ef9b2aadcea589900d6936dcb6986735",
            "ed94ebccedf1ce4cd743fa5e84da3074b503a49ea88c087ed301d836a4a1efbe", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt50-frontier", "435440ca1e5089124459cb600440fc3a6718664739d07427f460ec8eb5711bdb",
            "b69d8cafc9f19acb12f0b57f92ff9d11fa197af7c886300f9b14669d6b4a4315", "21c05aee7331964f1f116435dc237ea0b45fd05be026d6a15bfdaf3d03474db8",
            "784d03a2f175accffa6fdd27037db5719d4cea6d437f35ac64579c0b937bd4f0", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt51-frontier", "160a0cce3e4b96c3521a45cf110a178deb7507948455c51866c95264d9bec378",
            "03f5bb70217369563d28bbbcf0855b23842469ce5069127c93e278ea4243b68b", "435440ca1e5089124459cb600440fc3a6718664739d07427f460ec8eb5711bdb",
            "b69d8cafc9f19acb12f0b57f92ff9d11fa197af7c886300f9b14669d6b4a4315", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt52-frontier", "7a1c007681d3834c44f9fd03623651fae368faf930edb04dca724d5da927d05f",
            "6f4fe84dd052449a22e56c4dfd4cb5a5602662f58b28fce8dd7669caf6c02b8d", "160a0cce3e4b96c3521a45cf110a178deb7507948455c51866c95264d9bec378",
            "03f5bb70217369563d28bbbcf0855b23842469ce5069127c93e278ea4243b68b", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt53-frontier", "addb8459fbc3650e582e01074e8524d93199aa34614c19dffc8106d97cb1b0d5",
            "d1dd2037d663c1c1aa70adc4cedfe88524cc8f93b8047214f8a8f64eb5e38059", "7a1c007681d3834c44f9fd03623651fae368faf930edb04dca724d5da927d05f",
            "6f4fe84dd052449a22e56c4dfd4cb5a5602662f58b28fce8dd7669caf6c02b8d", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt54-frontier", "1aba5f0c02cc246f4fcba6f4b451e1dc109eb631d8d4033471de74b8bc5b977d",
            "84ec20107307337d028578b4cd3c272e6e4913ca800e08f778db5792f5a2900e", "addb8459fbc3650e582e01074e8524d93199aa34614c19dffc8106d97cb1b0d5",
            "d1dd2037d663c1c1aa70adc4cedfe88524cc8f93b8047214f8a8f64eb5e38059", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt55-frontier", "2777cd798c9853ccbf5941122ddaccab79f5f1e03b009bb7be9e1135a10851b7",
            "b77f2cbaf9de7c3b8e6dc6371c02f40889f8c081d5d19d220ed466ed5ef336dc", "1aba5f0c02cc246f4fcba6f4b451e1dc109eb631d8d4033471de74b8bc5b977d",
            "84ec20107307337d028578b4cd3c272e6e4913ca800e08f778db5792f5a2900e", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt56-frontier", "a7e24c5c2466bfefbe6e1ae78b9c8cfc0bdaebbd0c63c1e6ee06b0f2258eb084",
            "ef37903357f6c67911817b561d19919a6ae7361d33b87bf61999b9ef6699aa59", "2777cd798c9853ccbf5941122ddaccab79f5f1e03b009bb7be9e1135a10851b7",
            "b77f2cbaf9de7c3b8e6dc6371c02f40889f8c081d5d19d220ed466ed5ef336dc", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt57-frontier", "cf917c4de4ba2f0be31419cfd93be7516b60360a53f386be959bd2e60c6e83a1",
            "690935bd172705712b800f0dc1443a9370690795e4a1b5a3afd06226cf4942f4", "a7e24c5c2466bfefbe6e1ae78b9c8cfc0bdaebbd0c63c1e6ee06b0f2258eb084",
            "ef37903357f6c67911817b561d19919a6ae7361d33b87bf61999b9ef6699aa59", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt58-frontier", "971a7fcb48fdc6a68018fd460837a6915f04f88facb8b82f68968e7c00484fab",
            "44d98228f661ab77a5af421567422b6de97f437472372afc0a850e101a52dee4", "cf917c4de4ba2f0be31419cfd93be7516b60360a53f386be959bd2e60c6e83a1",
            "690935bd172705712b800f0dc1443a9370690795e4a1b5a3afd06226cf4942f4", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt59-frontier", "5ea8615e86389f0d6a622cce405253ac1e6f697307ccb86e1c3ebf89decaabd5",
            "798a122ca872fdcd434af62080a3bcc18af76dc30c4c15332be7c53efce339c2", "971a7fcb48fdc6a68018fd460837a6915f04f88facb8b82f68968e7c00484fab",
            "44d98228f661ab77a5af421567422b6de97f437472372afc0a850e101a52dee4", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt60-frontier", "2b9fd28225d60a780880c59e4f64f131dc7909813929323063a891f7fc0e34ab",
            "9d7b9f47eb5c95691578288cda96ee3365cadd3ca92718ce9272183d52ea373c", "5ea8615e86389f0d6a622cce405253ac1e6f697307ccb86e1c3ebf89decaabd5",
            "798a122ca872fdcd434af62080a3bcc18af76dc30c4c15332be7c53efce339c2", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt61-frontier", "99ab83d22ea4efbc9943285b23aae78245396b6e4e3447ab5a3ff88ca46b259a",
            "8ec1b143a86d2d9896b7ea6454a8ca6bdc966214d756567038fd0f801a440949", "2b9fd28225d60a780880c59e4f64f131dc7909813929323063a891f7fc0e34ab",
            "9d7b9f47eb5c95691578288cda96ee3365cadd3ca92718ce9272183d52ea373c", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt62-frontier", "f71ccf66c0b40d9f5b3c1f651ce02871e96a69e76bd5ef7fc866d9b1fdb91294",
            "b84a3677e9d456f40f3a24cdcb017ffbae85bc4ddfb12faaf3a008a611ac90b6", "99ab83d22ea4efbc9943285b23aae78245396b6e4e3447ab5a3ff88ca46b259a",
            "8ec1b143a86d2d9896b7ea6454a8ca6bdc966214d756567038fd0f801a440949", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt63-frontier", "5ef1230c0d9976dba66fc939b0b578d941cc8ff6c8048f05144c30fe18867634",
            "17122595881b7b2b3e75ecc119e6240366febfb3f2c66e4b121479b0f6e292f8", "f71ccf66c0b40d9f5b3c1f651ce02871e96a69e76bd5ef7fc866d9b1fdb91294",
            "b84a3677e9d456f40f3a24cdcb017ffbae85bc4ddfb12faaf3a008a611ac90b6", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt64-frontier", "d7d6ac975095d241ffedd618255f382c21e68910c9851d9e7efcdea66d5ee94f",
            "a984ae85cdb5755277e477555818bb0dd05167f978265c03f77e1b7534700778", "5ef1230c0d9976dba66fc939b0b578d941cc8ff6c8048f05144c30fe18867634",
            "17122595881b7b2b3e75ecc119e6240366febfb3f2c66e4b121479b0f6e292f8", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt65-frontier", "a95156609bff1aa8cd3e6719730470cd42b9b8e9f0dc7a214b8876f9afb1e030",
            "5df7c87b910c2357845070dc66fff761ee0b5f9c82f6cbc4ad57562e5fd9b213", "d7d6ac975095d241ffedd618255f382c21e68910c9851d9e7efcdea66d5ee94f",
            "a984ae85cdb5755277e477555818bb0dd05167f978265c03f77e1b7534700778", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt66-frontier", "22f2398409b65e5ad47cbe4358560cf28c812fe904aa4e5a6ffc2115e0f3756c",
            "7c19eab7f8c6e6cc775f9c02133b2a4a163ba8db105b23df0703975eec61b524", "a95156609bff1aa8cd3e6719730470cd42b9b8e9f0dc7a214b8876f9afb1e030",
            "5df7c87b910c2357845070dc66fff761ee0b5f9c82f6cbc4ad57562e5fd9b213", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt67-frontier", "38b561c44816913d613badaaa66bd0f732a941f83f0c4d1c7f49c3983cf8b437",
            "d7707883c9132add6ab768f5b1ca1c64c20c4d1c922d4357d5473a8dbefa9ab0", "22f2398409b65e5ad47cbe4358560cf28c812fe904aa4e5a6ffc2115e0f3756c",
            "7c19eab7f8c6e6cc775f9c02133b2a4a163ba8db105b23df0703975eec61b524", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt68-frontier", "b4c4af637aa2d8a8d7a4949c83be52cf5c3b18a7c45e4825adc3e50f8fb85e18",
            "f9e332dd29360eedce1e062bd293ec15eafcb398184bae77d38ee3e740d85f47", "a95156609bff1aa8cd3e6719730470cd42b9b8e9f0dc7a214b8876f9afb1e030",
            "5df7c87b910c2357845070dc66fff761ee0b5f9c82f6cbc4ad57562e5fd9b213", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt69-frontier", "8ed933b5978e91c8dae3a95668265102155680d23707f835e34f150d8710b188",
            "cc7f0e3faf1f4e639c5fe9a5fa1b4730f8555c85dbab42dfd8921900ca6b48a5", "b4c4af637aa2d8a8d7a4949c83be52cf5c3b18a7c45e4825adc3e50f8fb85e18",
            "f9e332dd29360eedce1e062bd293ec15eafcb398184bae77d38ee3e740d85f47", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt70-frontier", "dce4909e4b479d92ae3839527ce219e6df21c6705a17530935b011f36916ad62",
            "92fed27f9594e7481d858a4976d9589839bbdc72f14cc2f9a46d52c6a5e4dd5b", "8ed933b5978e91c8dae3a95668265102155680d23707f835e34f150d8710b188",
            "cc7f0e3faf1f4e639c5fe9a5fa1b4730f8555c85dbab42dfd8921900ca6b48a5", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt71-frontier", "08963a0a31ce590b696850b41d99945265f77baa6326073568b4167bebde60db",
            "316c18fe412b40f49176f08232a40fa807371c5edcdcef47bfb25cad16009de2", "dce4909e4b479d92ae3839527ce219e6df21c6705a17530935b011f36916ad62",
            "92fed27f9594e7481d858a4976d9589839bbdc72f14cc2f9a46d52c6a5e4dd5b", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt72-frontier", "0440c26f2a49fb4e7232d4798b81d43078c086ae803222f061c81f5cbab161cf",
            "91e20f88ae9c62803a6b3effc2ba879c66d2adbae26a02b35f8dae5119554a4c", "08963a0a31ce590b696850b41d99945265f77baa6326073568b4167bebde60db",
            "316c18fe412b40f49176f08232a40fa807371c5edcdcef47bfb25cad16009de2", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt73-frontier", "7d550fba16d7d7384e4e4e8e737dfe0fb103bba4c775c299555bf9f57ba5f692",
            "f40f6d50eead7581bed7af16a5354b05d8022252d576b49318cd38f19bc22c51", "d7d6ac975095d241ffedd618255f382c21e68910c9851d9e7efcdea66d5ee94f",
            "a984ae85cdb5755277e477555818bb0dd05167f978265c03f77e1b7534700778", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt74-frontier", "23546479dad4a476b4d0a8d80eaaf446ce75481b584d9e928bd2f0a26161352a",
            "d630fa9ebff7182df590ab0decbdf1d2eb387b722a283ef6b3528ee91638172a", "7d550fba16d7d7384e4e4e8e737dfe0fb103bba4c775c299555bf9f57ba5f692",
            "f40f6d50eead7581bed7af16a5354b05d8022252d576b49318cd38f19bc22c51", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt75-frontier", "4d49c39fafe592b46bbb2a54b9091b6308a76485fb9c382c3ea81929e4985b9c",
            "df5470ddaa844b2820a5545b09b23626e7af3bc438616b73593f16c343314b7e", "d7d6ac975095d241ffedd618255f382c21e68910c9851d9e7efcdea66d5ee94f",
            "a984ae85cdb5755277e477555818bb0dd05167f978265c03f77e1b7534700778", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt76-frontier", "0e8ee574c1417dcb137a97f59dd58acfa76408cd5976f01284fc840876fb967c",
            "447f9dd41817bfbd5dcd8a5319ed6385c80436264f8e8f023deb6a0d77f25dfe", "5ef1230c0d9976dba66fc939b0b578d941cc8ff6c8048f05144c30fe18867634",
            "17122595881b7b2b3e75ecc119e6240366febfb3f2c66e4b121479b0f6e292f8", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt77-frontier", "07bb0017835746949142f9b92ff77fd56c2f3015cd2c52e652291b632e88b080",
            "89d48d23f1596d44b7a2c3315a8c33119ab7112dda64f654817babfbcc672d3c", "0e8ee574c1417dcb137a97f59dd58acfa76408cd5976f01284fc840876fb967c",
            "447f9dd41817bfbd5dcd8a5319ed6385c80436264f8e8f023deb6a0d77f25dfe", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt78-frontier", "93910159543e9a5fc45e1da2c809a25f0b72181f00a4ce3ec5cedc91a9a69831",
            "ba7befc45ef98c61a59ce3c4628f050231dcd437b2fd96c2c17b716343397655", "07bb0017835746949142f9b92ff77fd56c2f3015cd2c52e652291b632e88b080",
            "89d48d23f1596d44b7a2c3315a8c33119ab7112dda64f654817babfbcc672d3c", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt79-frontier", "4cf553c6e8e06259d109f14d4d7a04c0ff8615d56e4ef9bfe658032a4ead4f4f",
            "d08a891a7f610b5c232f016b0fb68844b67845a2f50ebe7a532772f25acfe859", "93910159543e9a5fc45e1da2c809a25f0b72181f00a4ce3ec5cedc91a9a69831",
            "ba7befc45ef98c61a59ce3c4628f050231dcd437b2fd96c2c17b716343397655", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt80-frontier", "e22bcc011a4c532d8a97a0468ef9073990a9563cbb445680d764a980ae15874e",
            "230ef7a16ceb4323f3b0fc889a8a1c5555ca02faf8b9c0bc52cdc4250c4fb4c5", "4cf553c6e8e06259d109f14d4d7a04c0ff8615d56e4ef9bfe658032a4ead4f4f",
            "d08a891a7f610b5c232f016b0fb68844b67845a2f50ebe7a532772f25acfe859", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt81-frontier", "f6234d62191e7f39975936d1da9960036fd0ec924bf293604d4ef02cb3ac6f01",
            "b7eb4d6a7bd1d2b196d087e730fee5092ff6bc0868704043835472b80ada7266", "e22bcc011a4c532d8a97a0468ef9073990a9563cbb445680d764a980ae15874e",
            "230ef7a16ceb4323f3b0fc889a8a1c5555ca02faf8b9c0bc52cdc4250c4fb4c5", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt82-frontier", "9de0b49554ab268500a5dacbe933d28327530e960761fb214ef8b00958b2ff7c",
            "4546d25509f35a3af8edb19b199df2555ccc976a2de5a6be69ba78d9e5a17039", "f6234d62191e7f39975936d1da9960036fd0ec924bf293604d4ef02cb3ac6f01",
            "b7eb4d6a7bd1d2b196d087e730fee5092ff6bc0868704043835472b80ada7266", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt83-frontier", "187355021707789295c7078482ab7832d4388c0fc524d77747e56a06c7e66993",
            "004d6527179268f53b543a92b015c740748f1c880a5dea74f9568851e36e9f37", "9de0b49554ab268500a5dacbe933d28327530e960761fb214ef8b00958b2ff7c",
            "4546d25509f35a3af8edb19b199df2555ccc976a2de5a6be69ba78d9e5a17039", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt84-frontier", "bc37cb7546522e816bf2214e45975705f6073dd0c6cfc3813387b696ffb085ca",
            "7cac7f902aad14041364f661225bc935bccb30a18164936608e2117e6e25a7be", "187355021707789295c7078482ab7832d4388c0fc524d77747e56a06c7e66993",
            "004d6527179268f53b543a92b015c740748f1c880a5dea74f9568851e36e9f37", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt85-frontier", "9701568e22d88b903f06bdebf629a25051089513ceb35f839f58829637813b9c",
            "08f3b30f7711c32570220300da8781412361542eabe22fb20c5a51b1a6a5e2c1", "bc37cb7546522e816bf2214e45975705f6073dd0c6cfc3813387b696ffb085ca",
            "7cac7f902aad14041364f661225bc935bccb30a18164936608e2117e6e25a7be", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt86-frontier", "f19293981e4c708046ad2378e449de8edb9311a8d0f231c95e62bec9594dda51",
            "19092c919ee453f02b46db7b311d2681f8ecc4d298ba41f6932c1159e0b8000a", "9701568e22d88b903f06bdebf629a25051089513ceb35f839f58829637813b9c",
            "08f3b30f7711c32570220300da8781412361542eabe22fb20c5a51b1a6a5e2c1", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt87-frontier", "2c092ae11035bb4c265e000b2af6f6cddbfc659f3c0f510c288d4b379be8d3ab",
            "983c871b4ea61710248f54f988a22f518beb97af83c7671e2bc4e29786d2a9c1", "f19293981e4c708046ad2378e449de8edb9311a8d0f231c95e62bec9594dda51",
            "19092c919ee453f02b46db7b311d2681f8ecc4d298ba41f6932c1159e0b8000a", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt88-frontier", "30c696ca8d00dae27c2febb5f3b9fdcb0b51fcb4db1fe6c038862bf2caf6a259",
            "7fe60887769d92ddf9a8cf9b17c456d267a8849e77fe7c9eeb0aceeb0eb02643", "2c092ae11035bb4c265e000b2af6f6cddbfc659f3c0f510c288d4b379be8d3ab",
            "983c871b4ea61710248f54f988a22f518beb97af83c7671e2bc4e29786d2a9c1", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt89-frontier", "1f8e79e18b8fff00d4bf318a6f0c55de2354d749d50ca3b851c650246dbc4549",
            "e60ca8b3c31e4a2efe74a75c0b83aacc318862212d163e03dbcb68a67313d399", "30c696ca8d00dae27c2febb5f3b9fdcb0b51fcb4db1fe6c038862bf2caf6a259",
            "7fe60887769d92ddf9a8cf9b17c456d267a8849e77fe7c9eeb0aceeb0eb02643", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt90-frontier", "4ac2bcacfe0f1e316296dfda7a956b5fed57a40f07dfed0717172cfc6b5fa0a0",
            "2355f9693c84651d7c240f25ff0b97889945d2023982acf9d8f69ab94345852b", "1f8e79e18b8fff00d4bf318a6f0c55de2354d749d50ca3b851c650246dbc4549",
            "e60ca8b3c31e4a2efe74a75c0b83aacc318862212d163e03dbcb68a67313d399", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt91-frontier", "6dfa903f6a72b20b49e2ce276a402a11aaefee55f5b25920e83c396952debf0b",
            "f2e709e9113f3ec34c6b08bf6a9a27f311fc294a5be3b2a44ed73f956d56e796", "4ac2bcacfe0f1e316296dfda7a956b5fed57a40f07dfed0717172cfc6b5fa0a0",
            "2355f9693c84651d7c240f25ff0b97889945d2023982acf9d8f69ab94345852b", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt92-frontier", "7a78e8a7d1f812cb298542bedf5366284ff07ebedefc19de81617f9e42383add",
            "9d811e3e28b26ef29f2f5ce7bd73f8a32d7b4608bbb021a030eb8308b4752181", "6dfa903f6a72b20b49e2ce276a402a11aaefee55f5b25920e83c396952debf0b",
            "f2e709e9113f3ec34c6b08bf6a9a27f311fc294a5be3b2a44ed73f956d56e796", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt93-frontier", "33485f98e0b3e40d3220c61cad2a2768d4515c1debeaae0c692829f873c9e548",
            "30f1e0468d1ffe8c795770b85c61f94891cfb38b9eb07cbb9aae1f60e5405d22", "7a78e8a7d1f812cb298542bedf5366284ff07ebedefc19de81617f9e42383add",
            "9d811e3e28b26ef29f2f5ce7bd73f8a32d7b4608bbb021a030eb8308b4752181", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt94-frontier", "180d44c2e362bd2bdd5cac88e475b4b1ce52cac721ace4a60ff3807af1617fc7",
            "1f480bdf2df204d2e21d6dfedc072c4db9e7c1ce80852b89cde710b78b35aad0", "33485f98e0b3e40d3220c61cad2a2768d4515c1debeaae0c692829f873c9e548",
            "30f1e0468d1ffe8c795770b85c61f94891cfb38b9eb07cbb9aae1f60e5405d22", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt95-frontier", "3e4cc9ed052390fc7452a77ee83bc04ed36a6794ea85de5d3b446ccadf39a063",
            "903b53d1ad0c7d7c767b846cebac482cb8ed70ed7f922adc76903c5cc41697b9", "180d44c2e362bd2bdd5cac88e475b4b1ce52cac721ace4a60ff3807af1617fc7",
            "1f480bdf2df204d2e21d6dfedc072c4db9e7c1ce80852b89cde710b78b35aad0", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt96-frontier", "f718ab8741a566db70ab875243bd7dc6321cead098bc4f7d20a412a28089484c",
            "8ac5547fc6ee93ea9830b25fa53117f9036d4c4d63a6862a2171aa0106a10537", "3e4cc9ed052390fc7452a77ee83bc04ed36a6794ea85de5d3b446ccadf39a063",
            "903b53d1ad0c7d7c767b846cebac482cb8ed70ed7f922adc76903c5cc41697b9", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt97-frontier", "918ab881241f8cae6f5697cfa58374ef6c3590e193c9d08642213552d3b3baaa",
            "bb1ef099b600c0a4720c2be7b0c9aa87d601e0e24f352953f9c5fba3c2779349", "f718ab8741a566db70ab875243bd7dc6321cead098bc4f7d20a412a28089484c",
            "8ac5547fc6ee93ea9830b25fa53117f9036d4c4d63a6862a2171aa0106a10537", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt98-frontier", "06fab50fe6399935dc151a734f1c2e3316071f81d177273cf7b9ff29a68412e4",
            "bbf814a424985b9852e6585cb8a180500a9cacede6088ae860c8432634eb5b02", "918ab881241f8cae6f5697cfa58374ef6c3590e193c9d08642213552d3b3baaa",
            "bb1ef099b600c0a4720c2be7b0c9aa87d601e0e24f352953f9c5fba3c2779349", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt99-frontier", "dd015dfeb37d67c519c0e2fbd227d97986ddb3391967018ba7a965c65dfe7203",
            "b82cf24adf363c9d45582812730e5c27baec65a562ca0db918d9fbc409d378e2", "06fab50fe6399935dc151a734f1c2e3316071f81d177273cf7b9ff29a68412e4",
            "bbf814a424985b9852e6585cb8a180500a9cacede6088ae860c8432634eb5b02", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt100-frontier", "08cb6dac73f24eec41fec5576d67068f72360cd2fd335d409d46028797b9af1c",
            "50134c0974d32686d8520502c5070b6a9d311ca72d01dc5f14bda18f04a24214", "dd015dfeb37d67c519c0e2fbd227d97986ddb3391967018ba7a965c65dfe7203",
            "b82cf24adf363c9d45582812730e5c27baec65a562ca0db918d9fbc409d378e2", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt101-frontier", "4cca515241c1b6d41f7672d2bfa180bfe74d59d59ea25f1ab30a2c9d4e73c455",
            "a6a71813dcc77d0d38b34a1e724679872c78467524f61777651e59ff92bed59f", "08cb6dac73f24eec41fec5576d67068f72360cd2fd335d409d46028797b9af1c",
            "50134c0974d32686d8520502c5070b6a9d311ca72d01dc5f14bda18f04a24214", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt102-frontier", "571382b831bc42fb73d18ea2b9176fc77411cbf73591ec87634dd26631e48840",
            "5377ee263b97cedb7b6b895eb120aefff650d3dbb1fab8e87d26afbc40da4fd0", "4cca515241c1b6d41f7672d2bfa180bfe74d59d59ea25f1ab30a2c9d4e73c455",
            "a6a71813dcc77d0d38b34a1e724679872c78467524f61777651e59ff92bed59f", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt103-frontier", "3ee20179537d5e62bfe7b600d850442f0da71fb5125def5f6f3e4bba300e9f47",
            "71cc531bdeb2c77ba4acec863f4fa363d4d91a05998bcaf539d442db5663cd0d", "571382b831bc42fb73d18ea2b9176fc77411cbf73591ec87634dd26631e48840",
            "5377ee263b97cedb7b6b895eb120aefff650d3dbb1fab8e87d26afbc40da4fd0", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt104-frontier", "de230820ebce7e6341c385952c63f1e5ee73037de8d2346fae18c9b16929d9ce",
            "7cd3db92adbc944d32687bd14852c8aaf6a386de5ef8b7a00bdf284152a68d0e", "3ee20179537d5e62bfe7b600d850442f0da71fb5125def5f6f3e4bba300e9f47",
            "71cc531bdeb2c77ba4acec863f4fa363d4d91a05998bcaf539d442db5663cd0d", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt105-frontier", "38516803c141c3e04753698a29ddde7045aef55635c133f085c23922117280a5",
            "ab894728be434c64e3aaedd70e51fee96a69398f8bd10d5b4da8d4adf7b46580", "de230820ebce7e6341c385952c63f1e5ee73037de8d2346fae18c9b16929d9ce",
            "7cd3db92adbc944d32687bd14852c8aaf6a386de5ef8b7a00bdf284152a68d0e", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt106-frontier", "692bccd0160d72d0eeb172dc2fa37526b3538915b5959853b5453c5e74187e32",
            "da0a362d9b3e546214081f6fd9077557e8053acb3c52ccecc0a52cb8f356b3be", "38516803c141c3e04753698a29ddde7045aef55635c133f085c23922117280a5",
            "ab894728be434c64e3aaedd70e51fee96a69398f8bd10d5b4da8d4adf7b46580", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt107-frontier", "fa856bf151df05bf0a139ae27c6be4bff0bbfe3950a710bd75fa35c50f843486",
            "e24cb3244ac39665221d9c77537eaeea991aab35fe372127dc940290bd5a8f73", "692bccd0160d72d0eeb172dc2fa37526b3538915b5959853b5453c5e74187e32",
            "da0a362d9b3e546214081f6fd9077557e8053acb3c52ccecc0a52cb8f356b3be", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt108-frontier", "2cd5c4e1a84d8d34c3f984c55644a9d1cea7147e466bd36795fba5d275806fea",
            "0340d196563e616c0f878492c218347171861dde43123064710f47614207ad02", "fa856bf151df05bf0a139ae27c6be4bff0bbfe3950a710bd75fa35c50f843486",
            "e24cb3244ac39665221d9c77537eaeea991aab35fe372127dc940290bd5a8f73", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt109-frontier", "093392e75fd5b21cf369f3c19abbea17f04a8ee42ea68c9e10019016758e5210",
            "22110c100b18e94ea9ef12f40be58be437d366d68bdca60f0d3e88b240c903b0", "2cd5c4e1a84d8d34c3f984c55644a9d1cea7147e466bd36795fba5d275806fea",
            "0340d196563e616c0f878492c218347171861dde43123064710f47614207ad02", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt110-frontier", "99c44c0e32c4ccc61cc302a0c9d9bb772678b261f223b79129299fc36a036d34",
            "a5228fc72f0608d252c4d8424c1766f377a7004a8bc0801402b6345e0061d027", "093392e75fd5b21cf369f3c19abbea17f04a8ee42ea68c9e10019016758e5210",
            "22110c100b18e94ea9ef12f40be58be437d366d68bdca60f0d3e88b240c903b0", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt111-frontier", "a4217d902b2d6279d3c0269e760b7519447b659c8d0b6aa513d010edbb53523d",
            "a7ab0fd47c226eed0e70a7d636d043b8ad6fb008046871979d24ae35b5fbe7ed", "99c44c0e32c4ccc61cc302a0c9d9bb772678b261f223b79129299fc36a036d34",
            "a5228fc72f0608d252c4d8424c1766f377a7004a8bc0801402b6345e0061d027", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt112-frontier", "4122d6809ae81831ca2b6fbd4f0f92083d7bbf6fe75600a64bb7a23bede205e4",
            "af844997d41814581d71b54f75c032d4e1ce0dbde90e1879c45c3b452e742b4c", "a4217d902b2d6279d3c0269e760b7519447b659c8d0b6aa513d010edbb53523d",
            "a7ab0fd47c226eed0e70a7d636d043b8ad6fb008046871979d24ae35b5fbe7ed", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt113-frontier", "c37c0ed9edc82092c45dbdcbfec4ffe5241c098decd746bd0477ce78d67e415a",
            "bd5808e52ce5e354e25ea15f3492ec38f4f15467ff162e977e1882a1fbe168c2", "4122d6809ae81831ca2b6fbd4f0f92083d7bbf6fe75600a64bb7a23bede205e4",
            "af844997d41814581d71b54f75c032d4e1ce0dbde90e1879c45c3b452e742b4c", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt114-frontier", "c684b5c9a5377fee001af9929d4c9ec569e771bcf20cdf6749a8df35076746c0",
            "aa65455490e7eb3552c63891d7410c367461d42de5f299526fbd5ab2a806cc12", "c37c0ed9edc82092c45dbdcbfec4ffe5241c098decd746bd0477ce78d67e415a",
            "bd5808e52ce5e354e25ea15f3492ec38f4f15467ff162e977e1882a1fbe168c2", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt115-frontier", "0582f74c1175c1a3814c1627091bd6040156ea942eb22cf6a4cd9a1295968a4a",
            "3df69e59a9620ff709519378ee5fcf8f2b347f6dc615e44c6e2e92f93042a9e4", "c684b5c9a5377fee001af9929d4c9ec569e771bcf20cdf6749a8df35076746c0",
            "aa65455490e7eb3552c63891d7410c367461d42de5f299526fbd5ab2a806cc12", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt116-frontier", "ffbfa128443405ac16267b1e70b3badf7dc3a3838bf9d13462b0b2ac8babdfec",
            "beefc3661435aa14e112ff1e9a93fa27b3d646cc4d018a61e2b8f6d6942c9b22", "0582f74c1175c1a3814c1627091bd6040156ea942eb22cf6a4cd9a1295968a4a",
            "3df69e59a9620ff709519378ee5fcf8f2b347f6dc615e44c6e2e92f93042a9e4", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt117-frontier", "574c39f624f543bde7e1b70f009b5ba31de305a6673d616a239a675d890bd8e1",
            "4cd11124f885c876c7de9e02f308ddb66d92913a6183227375807e353c0ab465", "ffbfa128443405ac16267b1e70b3badf7dc3a3838bf9d13462b0b2ac8babdfec",
            "beefc3661435aa14e112ff1e9a93fa27b3d646cc4d018a61e2b8f6d6942c9b22", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt118-frontier", "ae73785ae1d8fafb5391fc9e3367922937a6dbc1217a6327d5fd629fdaf605fb",
            "d5894afba47dd655c83b845ed9d5048df0705f6281eb9d85583bacccc7f38038", "574c39f624f543bde7e1b70f009b5ba31de305a6673d616a239a675d890bd8e1",
            "4cd11124f885c876c7de9e02f308ddb66d92913a6183227375807e353c0ab465", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt119-frontier", "0046f8500f1faf1ff37389b201a4a9cb3f57134a633bf59365642fc818b9a778",
            "46ce5fa950c011ce570bc49f0414e4bbd340b03fe5da33e6b17a5903ebd4fa01", "ae73785ae1d8fafb5391fc9e3367922937a6dbc1217a6327d5fd629fdaf605fb",
            "d5894afba47dd655c83b845ed9d5048df0705f6281eb9d85583bacccc7f38038", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt120-frontier", "0934653ee5e811fadb73c2e2eb905331f0b641c88d09df4a0405419da7f61f75",
            "72b76957bf50aab44926a0f829eacd4c2a55080d1dfbd0b989d53f0135b2006b", "0046f8500f1faf1ff37389b201a4a9cb3f57134a633bf59365642fc818b9a778",
            "46ce5fa950c011ce570bc49f0414e4bbd340b03fe5da33e6b17a5903ebd4fa01", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt121-frontier", "30e340a825b5835361e3d9389dcf76fd91b4bd4df6caf398ea1c5afef7f15f57",
            "adb5f8da45b46d5c5223072487b2d8e34dbe05587583215133b49b51577990cf", "0934653ee5e811fadb73c2e2eb905331f0b641c88d09df4a0405419da7f61f75",
            "72b76957bf50aab44926a0f829eacd4c2a55080d1dfbd0b989d53f0135b2006b", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt122-frontier", "1f600d00ebd839f0bb7c6b953c2028f506474cdda90efdb78725f2ea67047c55",
            "c4c7bfb9e63e4b55dc22d6a6a99c09a63e4a735ff0c2c9ab51126eee1df33c20", "30e340a825b5835361e3d9389dcf76fd91b4bd4df6caf398ea1c5afef7f15f57",
            "adb5f8da45b46d5c5223072487b2d8e34dbe05587583215133b49b51577990cf", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt123-frontier", "5bd680b54fd9ed7f9279df12fc6becc9273866ae275703095897820fae6dc9b3",
            "067b13fe5b441acc1b53877a3a7622b91df3e8d675fcc20e9a646cd02b64c326", "1f600d00ebd839f0bb7c6b953c2028f506474cdda90efdb78725f2ea67047c55",
            "c4c7bfb9e63e4b55dc22d6a6a99c09a63e4a735ff0c2c9ab51126eee1df33c20", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt124-frontier", "986a24b0014006273306c774ba44f318c825116f0bda585029c61b0fbd1f352c",
            "073c96151d6b84f1fdec400c46d2303b46c70733bfbb3b3e5589d00c96c33420", "5bd680b54fd9ed7f9279df12fc6becc9273866ae275703095897820fae6dc9b3",
            "067b13fe5b441acc1b53877a3a7622b91df3e8d675fcc20e9a646cd02b64c326", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt125-frontier", "8bad424c91f421ff8f4fa093c047c49b25135556e64ebc4a6c4544c972a6f5f2",
            "157991b2031797809bb36c2a675133ff6d097f5c6730747bb2f91e5786f56a10", "986a24b0014006273306c774ba44f318c825116f0bda585029c61b0fbd1f352c",
            "073c96151d6b84f1fdec400c46d2303b46c70733bfbb3b3e5589d00c96c33420", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt126-frontier", "35c6b65a640f842586694a920df7c9df2f0fe9fbcb89d71e070b6fac98f2b95c",
            "1e17f33aafa91b0cf878f4dd8bbd6ee89ef0d12a56a659116f1aba50cec77387", "8bad424c91f421ff8f4fa093c047c49b25135556e64ebc4a6c4544c972a6f5f2",
            "157991b2031797809bb36c2a675133ff6d097f5c6730747bb2f91e5786f56a10", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt127-frontier", "ec3a2f0674290bd767e1164820285de0240b9ec4fdb514e628e3b985d4bba6ce",
            "6438d2e5aa849742f9f364a306a71dff13391af0bbd43ccc538c0012bf0ea8a4", "35c6b65a640f842586694a920df7c9df2f0fe9fbcb89d71e070b6fac98f2b95c",
            "1e17f33aafa91b0cf878f4dd8bbd6ee89ef0d12a56a659116f1aba50cec77387", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt128-frontier", "1c23117dd39fc9c670d92a5e57c7ef3aa9bdd23b7edf8076995035c24836bbab",
            "513af504bb921f3722e8ec6313ead84a8f251a16924d82b8ddf7b60382b993a5", "ec3a2f0674290bd767e1164820285de0240b9ec4fdb514e628e3b985d4bba6ce",
            "6438d2e5aa849742f9f364a306a71dff13391af0bbd43ccc538c0012bf0ea8a4", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt129-frontier", "e2529adcd9fb3c75dbc4d3dd1abd7983de051e3c06a6cb43bf27a69820eb4d05",
            "42eed80bcb5d10ba85606cd4111345ac9da45109bc513dee55744a4869ced4b3", "1c23117dd39fc9c670d92a5e57c7ef3aa9bdd23b7edf8076995035c24836bbab",
            "513af504bb921f3722e8ec6313ead84a8f251a16924d82b8ddf7b60382b993a5", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt130-frontier", "2fb0364d20326d238d53d993eebca920c440646d482a7ec69eaed75504c31f3d",
            "760d30062e64d47e6f9f0f87f29d436f5c2026e763e3391786ee37e2976d4e4f", "e2529adcd9fb3c75dbc4d3dd1abd7983de051e3c06a6cb43bf27a69820eb4d05",
            "42eed80bcb5d10ba85606cd4111345ac9da45109bc513dee55744a4869ced4b3", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt131-frontier", "7a5a361dfb69a88f26b93425b848c1579e90cd6912c52d2371867b3e6475577f",
            "0a469e0fd3ca458fa88ed968c4870a331ad81ee27e9061202afd325c34675ea7", "2fb0364d20326d238d53d993eebca920c440646d482a7ec69eaed75504c31f3d",
            "760d30062e64d47e6f9f0f87f29d436f5c2026e763e3391786ee37e2976d4e4f", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt132-frontier", "33579f49eb988c2727620948e43a73108e57068c62f74fbe03da6753c4973a00",
            "fe00710ada26e1f167245964d4968035615fe7aff74759c6e25664b9828bf523", "7a5a361dfb69a88f26b93425b848c1579e90cd6912c52d2371867b3e6475577f",
            "0a469e0fd3ca458fa88ed968c4870a331ad81ee27e9061202afd325c34675ea7", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt133-frontier", "ef2863061b4a76dee5728def11878d3cceebe4098d02c0886708e612f16384d5",
            "3c29e0db87ed0a314085bf176d3eedea7c75b625493a29d2532b6f3168ab6134", "33579f49eb988c2727620948e43a73108e57068c62f74fbe03da6753c4973a00",
            "fe00710ada26e1f167245964d4968035615fe7aff74759c6e25664b9828bf523", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt134-frontier", "d8a3dcdcea21a5782b8b765a305a054db3a5d76aa2090c8fe9b2e540e2f593ed",
            "178639f07080ae6dfe8d03fde62e4ff9db390277fc4680e9525bcf9cc93b3a18", "ef2863061b4a76dee5728def11878d3cceebe4098d02c0886708e612f16384d5",
            "3c29e0db87ed0a314085bf176d3eedea7c75b625493a29d2532b6f3168ab6134", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt135-frontier", "82e36adfea8ed5cc7951ff8c7299483c8901265d183cb9e3bfa4ac4bce0332a1",
            "8e6b928b8245e59dbf77bd257cd9b1b0dcf019d80979c7c9a1f966b9d425e6a5", "d8a3dcdcea21a5782b8b765a305a054db3a5d76aa2090c8fe9b2e540e2f593ed",
            "178639f07080ae6dfe8d03fde62e4ff9db390277fc4680e9525bcf9cc93b3a18", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt136-frontier", "c56827111d28996a2a942164ff9e66f24fc9fd068d344507ca430bf36be94c80",
            "dd098035f78cfea5d4382b5ce8a863ea65fc7e418c66917ee06b2c8afb6102fe", "82e36adfea8ed5cc7951ff8c7299483c8901265d183cb9e3bfa4ac4bce0332a1",
            "8e6b928b8245e59dbf77bd257cd9b1b0dcf019d80979c7c9a1f966b9d425e6a5", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt137-frontier", "f5ae0ff93dde0679a8d793cf2fe4f9603bad4cf86c730c3921545a3765bc3560",
            "3bd7c248d196c4e786cf668e2d441e255febfc88ee0325cc95a06f986e8290ed", "c56827111d28996a2a942164ff9e66f24fc9fd068d344507ca430bf36be94c80",
            "dd098035f78cfea5d4382b5ce8a863ea65fc7e418c66917ee06b2c8afb6102fe", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt138-frontier", "7a5d2991b24c08efaed3360988e0d486c90db83a1f946326925aeaa4d6103d18",
            "3462f951dd70b6c5ba2b4a63493dc3ad137d5ca89ed1209f9574a7889199424f", "f5ae0ff93dde0679a8d793cf2fe4f9603bad4cf86c730c3921545a3765bc3560",
            "3bd7c248d196c4e786cf668e2d441e255febfc88ee0325cc95a06f986e8290ed", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt139-frontier", "d5d02efc3d6a7f59226e6276cc79480f37fb4fd71a32098803f3cfae446b77c2",
            "c2b4cff1023136d14cd6edcdbc16ada287c0a372680809e2b5de184731831c46", "7a5d2991b24c08efaed3360988e0d486c90db83a1f946326925aeaa4d6103d18",
            "3462f951dd70b6c5ba2b4a63493dc3ad137d5ca89ed1209f9574a7889199424f", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt140-frontier", "640500a3b804ee3d80a5a39798f79f6f6088cf25010e59f0928afc9a0187b28f",
            "dec3eb2824e8f55a5e44f9c33ae63ea34fb057fa5537a26f4034006dbe061e6d", "d5d02efc3d6a7f59226e6276cc79480f37fb4fd71a32098803f3cfae446b77c2",
            "c2b4cff1023136d14cd6edcdbc16ada287c0a372680809e2b5de184731831c46", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt141-frontier", "3114a1075092c79c73918de8f153b02f5eb3b2a21f066995719964108465b43f",
            "2f4779a141b7b43f8cd804ff7345856e76d2653f48a964d3224cf3cf220a96eb", "640500a3b804ee3d80a5a39798f79f6f6088cf25010e59f0928afc9a0187b28f",
            "dec3eb2824e8f55a5e44f9c33ae63ea34fb057fa5537a26f4034006dbe061e6d", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt142-frontier", "352a08822fb93000f24226571cee29f8c3dc7b6409858533d3c19ed1f3f162ed",
            "7eaa22d2838f15944a64d391586b8f2ebf3103d1a7b2d746357806de49e3df52", "3114a1075092c79c73918de8f153b02f5eb3b2a21f066995719964108465b43f",
            "2f4779a141b7b43f8cd804ff7345856e76d2653f48a964d3224cf3cf220a96eb", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt143-frontier", "8c7afc3c15eadddaf1cd79d22be047e30086b4a3b32417991f9c68138d724874",
            "4f4b53705674dc035753040a8b7151489faabb522938c5c9adc255986bc78b4c", "352a08822fb93000f24226571cee29f8c3dc7b6409858533d3c19ed1f3f162ed",
            "7eaa22d2838f15944a64d391586b8f2ebf3103d1a7b2d746357806de49e3df52", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt144-frontier", "aa5face060609b7a15e610b1f3c9302519e1e172e5416dc6824a18e7db62087c",
            "dbf05adb3c0e2e4412d87e42653bcef453ef37c6575d20fea596a1042044db8e", "8c7afc3c15eadddaf1cd79d22be047e30086b4a3b32417991f9c68138d724874",
            "4f4b53705674dc035753040a8b7151489faabb522938c5c9adc255986bc78b4c", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt145-frontier", "5d49610477f73fe0a0b327a852c3dc1994ea167ebefbab5d98bb7b9c229fabaf",
            "6af30d95557b6c41e492ee346807ab6a29bfdecb35331f84dd6cac197f2dddb3", "aa5face060609b7a15e610b1f3c9302519e1e172e5416dc6824a18e7db62087c",
            "dbf05adb3c0e2e4412d87e42653bcef453ef37c6575d20fea596a1042044db8e", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt146-frontier", "1d59b35f7e63064138644d20d2108295d85a1b827caf10754d3330fefe84077b",
            "9ff3a05beb405ecc1833a3f4519fad0f458e4b4efcaed49726d68759a9595b82", "5d49610477f73fe0a0b327a852c3dc1994ea167ebefbab5d98bb7b9c229fabaf",
            "6af30d95557b6c41e492ee346807ab6a29bfdecb35331f84dd6cac197f2dddb3", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt147-frontier", "246132dd308b204390b71e59a91eaa05b1f03eca37d30b9ced19690cc0c7c7a3",
            "e63cc045fd64048737a502460a7116d9b126d5bf1dad78a15919e35b5e622483", "1d59b35f7e63064138644d20d2108295d85a1b827caf10754d3330fefe84077b",
            "9ff3a05beb405ecc1833a3f4519fad0f458e4b4efcaed49726d68759a9595b82", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt148-frontier", "6f80d1c2137cf13f736c52a180376e38c25f3e2d15ca5caa63f2f118b26c8f4d",
            "dc4ae51c0fe99c0806fd052e3ca896a6980cb74965097989973d23188544a4c7", "246132dd308b204390b71e59a91eaa05b1f03eca37d30b9ced19690cc0c7c7a3",
            "e63cc045fd64048737a502460a7116d9b126d5bf1dad78a15919e35b5e622483", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt149-frontier", "78557d1e3d04b03051efdcbf5795ba9e120b3d60be3b877ae893696a90ca96bd",
            "edfbf8daf3febd4e50ae1de338ac09eb69d7e96047ecb30e6caad91d73a39ace", "6f80d1c2137cf13f736c52a180376e38c25f3e2d15ca5caa63f2f118b26c8f4d",
            "dc4ae51c0fe99c0806fd052e3ca896a6980cb74965097989973d23188544a4c7", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt150-frontier", "d818649ed1e405fae0267dfc46f535a29d4b2473740239efa816f35232335032",
            "81479c4ec1f92f31070c1d7138eb59368c793dd23ea0a30a81edca95af1c8479", "78557d1e3d04b03051efdcbf5795ba9e120b3d60be3b877ae893696a90ca96bd",
            "edfbf8daf3febd4e50ae1de338ac09eb69d7e96047ecb30e6caad91d73a39ace", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt151-frontier", "9e6fb222ee716c206728850336a1bb46911c748be86fbdf3f4da0d5a5541a1ad",
            "3eb7fc0f7ac179260ffea9157be333dc5cebfcfda4e815c4706bd899c6a9f3d9", "d818649ed1e405fae0267dfc46f535a29d4b2473740239efa816f35232335032",
            "81479c4ec1f92f31070c1d7138eb59368c793dd23ea0a30a81edca95af1c8479", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt152-frontier", "52adea68f5209f9bdc0b497732e01e8cb418c4dade3aa74cd22aca221cb1a208",
            "51ddd52e836e0c093100344347dac9b1d0b22bbf2a609407fd6b6f2120f55352", "9e6fb222ee716c206728850336a1bb46911c748be86fbdf3f4da0d5a5541a1ad",
            "3eb7fc0f7ac179260ffea9157be333dc5cebfcfda4e815c4706bd899c6a9f3d9", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt153-frontier", "2a76aca40059f6205cf704980e753f72cd1a21eacf543296f0c6fa7dd438e8b7",
            "1e9a3a827899548177ec5f82b591aaf31e39f91fa37a8ec3685f79d7db3b41f4", "52adea68f5209f9bdc0b497732e01e8cb418c4dade3aa74cd22aca221cb1a208",
            "51ddd52e836e0c093100344347dac9b1d0b22bbf2a609407fd6b6f2120f55352", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt154-frontier", "983bd027f3d7314b857906da24acb3d1a2a3be165fe9225dc64de38d7d89064c",
            "65302c49e2067bd50263fa125df975e660caa2b2ac61eda2cd8edd3f820acd24", "2a76aca40059f6205cf704980e753f72cd1a21eacf543296f0c6fa7dd438e8b7",
            "1e9a3a827899548177ec5f82b591aaf31e39f91fa37a8ec3685f79d7db3b41f4", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt155-frontier", "c0aa8f88749f0d326917016d4fec66d1f8b329c983c49a6241995ab0916f5713",
            "c8461994e7b676335510fb21d3af885d2a03971844bfdf7b7d54e954fbea34e9", "983bd027f3d7314b857906da24acb3d1a2a3be165fe9225dc64de38d7d89064c",
            "65302c49e2067bd50263fa125df975e660caa2b2ac61eda2cd8edd3f820acd24", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt156-frontier", "4e8b27e13fb88fc6587f67d73170fc2889bdd8bb94ce1ffa50ba211047f890b9",
            "d9e73215d43ce11297ecd2ac8022df40159e871fbe782fa1e0a60646a5db6dd5", "c0aa8f88749f0d326917016d4fec66d1f8b329c983c49a6241995ab0916f5713",
            "c8461994e7b676335510fb21d3af885d2a03971844bfdf7b7d54e954fbea34e9", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt157-frontier", "e571bed9ab3b6c2a3246617de2e7f91f6452cf9f0760b231b4a062fa02c2a57a",
            "b1892ec89024444e203ffd8f0acb76d61d9d96db63ccb3b38ea18ccc27e968e9", "4e8b27e13fb88fc6587f67d73170fc2889bdd8bb94ce1ffa50ba211047f890b9",
            "d9e73215d43ce11297ecd2ac8022df40159e871fbe782fa1e0a60646a5db6dd5", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt158-frontier", "d487cb413cdc43e67ddb57ec72485fc36d833484ef063d90224d895353ae4924",
            "6aa43e015dd2229ba954de4ad16056e76952377ee07eb5e4349b5c61096cd0a9", "e571bed9ab3b6c2a3246617de2e7f91f6452cf9f0760b231b4a062fa02c2a57a",
            "b1892ec89024444e203ffd8f0acb76d61d9d96db63ccb3b38ea18ccc27e968e9", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt159-frontier", "ad53c552fa10e20dcaac35bf87d62d0823e8e7a135a8c94af42484b8129ca242",
            "cfad205dbdb59e0fcf7d8d022a98641cb24cc09674018a795cbc8d15596f3712", "d487cb413cdc43e67ddb57ec72485fc36d833484ef063d90224d895353ae4924",
            "6aa43e015dd2229ba954de4ad16056e76952377ee07eb5e4349b5c61096cd0a9", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt160-frontier", "c57db96ccee54f7c85f276179b54cd3d5dd8e2c3c3ed3e6dd5181472deb588ca",
            "2373a7df7df6ecc8bb0443220cd4a54c9c67b42b20a121e69186210beb1df63c", "ad53c552fa10e20dcaac35bf87d62d0823e8e7a135a8c94af42484b8129ca242",
            "cfad205dbdb59e0fcf7d8d022a98641cb24cc09674018a795cbc8d15596f3712", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt161-frontier", "7b668cb7794acb7ab9214ff948076104e470323af37b3bc5505e1016ad618659",
            "d87f6f94c1434a1a94a2ee453062ad457d8f6f3ce37affb7e2fa74c9a2882169", "c57db96ccee54f7c85f276179b54cd3d5dd8e2c3c3ed3e6dd5181472deb588ca",
            "2373a7df7df6ecc8bb0443220cd4a54c9c67b42b20a121e69186210beb1df63c", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt162-frontier", "df0f4360bc6358dcf68d04862778723cb269f96049fb823a977caf5437658db1",
            "9b8e81593c074058b7451e9c385f6c42191e327ca9fd5007f120f1ed55f1302b", "7b668cb7794acb7ab9214ff948076104e470323af37b3bc5505e1016ad618659",
            "d87f6f94c1434a1a94a2ee453062ad457d8f6f3ce37affb7e2fa74c9a2882169", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt163-frontier", "d55f9ab3d4249ca0501c80a626b6e8b71ffddccbf5e8a817af980d5e23c7d8e6",
            "f3f283bf38addd723d07898f6217a5e3798a6b9b316a870d7d8388baef53b0a5", "df0f4360bc6358dcf68d04862778723cb269f96049fb823a977caf5437658db1",
            "9b8e81593c074058b7451e9c385f6c42191e327ca9fd5007f120f1ed55f1302b", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt164-frontier", "550cbf7771ac00e74428f1f50fea76ccccce46a291c5b940b231b7d7f97ec445",
            "18f662f0864247b35e5b3fa02653838ec299e5ad8d1ddbd4388359cc87055953", "d55f9ab3d4249ca0501c80a626b6e8b71ffddccbf5e8a817af980d5e23c7d8e6",
            "f3f283bf38addd723d07898f6217a5e3798a6b9b316a870d7d8388baef53b0a5", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt165-frontier", "2d0ae3bf43559ce76464c05bdcc229fce2c0568838d6846485549075188b9ab3",
            "ee9e75d28da9a54bce2e07cf88685554f903422d9c5df1e8d28b82896c0a8b28", "550cbf7771ac00e74428f1f50fea76ccccce46a291c5b940b231b7d7f97ec445",
            "18f662f0864247b35e5b3fa02653838ec299e5ad8d1ddbd4388359cc87055953", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt166-frontier", "d0f17646b4f6029b1bd262c5bd281075194b12f0008173bdf5524f63b556b326",
            "3e1eb9d8cb88681c272ec0e35fd7398597b1003412b0a40c1b333e6b89808e87", "2d0ae3bf43559ce76464c05bdcc229fce2c0568838d6846485549075188b9ab3",
            "ee9e75d28da9a54bce2e07cf88685554f903422d9c5df1e8d28b82896c0a8b28", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt167-frontier", "ab1beea69fdbb7ec544218c6abd720593608ea9e0b708f2fa041c0852777caaa",
            "62c248e58d7119fb465c14b7f4598c45dfdcd067ca0d5fdc359411816459f003", "d0f17646b4f6029b1bd262c5bd281075194b12f0008173bdf5524f63b556b326",
            "3e1eb9d8cb88681c272ec0e35fd7398597b1003412b0a40c1b333e6b89808e87", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt168-frontier", "7c5f872e7b4dd277449b5bf07638a8f1d0d8ed77a9c89878e4a0fa7335137b33",
            "626622d75ab525cb628c1d4caaccfe0deaa03e4f01641aacd6e2473e34e7b6da", "ab1beea69fdbb7ec544218c6abd720593608ea9e0b708f2fa041c0852777caaa",
            "62c248e58d7119fb465c14b7f4598c45dfdcd067ca0d5fdc359411816459f003", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt169-frontier", "e58490280a0684db8f65c3d94500a40191e1b7ecd10c801e7fe047024e2bfe60",
            "598b01410fda77cb91a354b16f8c60680489264baacbff7223cc549a1555043f", "7c5f872e7b4dd277449b5bf07638a8f1d0d8ed77a9c89878e4a0fa7335137b33",
            "626622d75ab525cb628c1d4caaccfe0deaa03e4f01641aacd6e2473e34e7b6da", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt170-frontier", "d302b648950695878e7031e15c923e53e01d7f7070f980689fce515de88e67ad",
            "c071192f68c01197230c4887f714c855784e35c058431402aa4ee125ea152098", "e58490280a0684db8f65c3d94500a40191e1b7ecd10c801e7fe047024e2bfe60",
            "598b01410fda77cb91a354b16f8c60680489264baacbff7223cc549a1555043f", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt171-frontier", "c05dd77b6dad4e2bec76a27d1ab0baafd18b6e7d10ce317a1fd3f2c28b080efe",
            "d9a80b37015cbfb7389ab10f5720c9b3a35beb7f20aa02b8950560eb54f75492", "d302b648950695878e7031e15c923e53e01d7f7070f980689fce515de88e67ad",
            "c071192f68c01197230c4887f714c855784e35c058431402aa4ee125ea152098", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt172-frontier", "159fad0b4bb4d1468b1f3a386e2dd56535fa3e94abdf5e05bdbdbb5d6776feee",
            "54421cdcdb328412647b03150e0ea13e6aeafe49c330366a178350b640402411", "c05dd77b6dad4e2bec76a27d1ab0baafd18b6e7d10ce317a1fd3f2c28b080efe",
            "d9a80b37015cbfb7389ab10f5720c9b3a35beb7f20aa02b8950560eb54f75492", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt173-frontier", "8f1472a00ceb2ee4dec3701afb06e0f8657207cdcd5c3b8c5d5dc2ccaafeb003",
            "46a88e2077d94bf29baa3257616d731db0cf146e41279a5efeef5504253c3f3f", "159fad0b4bb4d1468b1f3a386e2dd56535fa3e94abdf5e05bdbdbb5d6776feee",
            "54421cdcdb328412647b03150e0ea13e6aeafe49c330366a178350b640402411", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt174-frontier", "a01bda777b105514b18b6e2c36248c317e94e7d6a2a47584da76232911a3e393",
            "4c8737b43b004fbb9514dcb6fb0495081d78aaeeecafd372298fc8ffcab53d9f", "8f1472a00ceb2ee4dec3701afb06e0f8657207cdcd5c3b8c5d5dc2ccaafeb003",
            "46a88e2077d94bf29baa3257616d731db0cf146e41279a5efeef5504253c3f3f", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt175-frontier", "02408f7c9cd9a2db8a14dc75b467edeca21763d533c779ca246bf4397ee46eef",
            "e367623aa8d697fd9aea49cba3e59f406e169c38df487cc110f8e3ab00bd9b8c", "a01bda777b105514b18b6e2c36248c317e94e7d6a2a47584da76232911a3e393",
            "4c8737b43b004fbb9514dcb6fb0495081d78aaeeecafd372298fc8ffcab53d9f", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt176-frontier", "091f455e2bbcd38a01a1b3b98b20cc0faf669fb593456e9e58e265eecea62303",
            "c63a432d13ca028e42f5b767a75009355bd8853c97fd58548743e1032ad56603", "02408f7c9cd9a2db8a14dc75b467edeca21763d533c779ca246bf4397ee46eef",
            "e367623aa8d697fd9aea49cba3e59f406e169c38df487cc110f8e3ab00bd9b8c", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt177-frontier", "103d251cd6ad0eef441a3152493aef5ad49888badb860472414558de4fcac33e",
            "f79ea5eddc126838db6028cfb97c5dd6400f8bc377af7b79e49b325b1170f4c4", "091f455e2bbcd38a01a1b3b98b20cc0faf669fb593456e9e58e265eecea62303",
            "c63a432d13ca028e42f5b767a75009355bd8853c97fd58548743e1032ad56603", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt178-frontier", "4dc766d4d5a8ed5659ad4680fdef3a6a7f96f4aaa72edbb2864c6666f36a0900",
            "22438600136f8ca1e2e2fb06ad3b13433f931857402abb52fa88db1acc134fa4", "103d251cd6ad0eef441a3152493aef5ad49888badb860472414558de4fcac33e",
            "f79ea5eddc126838db6028cfb97c5dd6400f8bc377af7b79e49b325b1170f4c4", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt179-frontier", "ea06f780f7e084de83eff1a27121d65596dfa47e28683296055be0be024e7d30",
            "06f9099e223e062a02729a5623917778ee6142339b92855d4801a403096e8ee9", "4dc766d4d5a8ed5659ad4680fdef3a6a7f96f4aaa72edbb2864c6666f36a0900",
            "22438600136f8ca1e2e2fb06ad3b13433f931857402abb52fa88db1acc134fa4", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt180-frontier", "16735e7b9d742b22774a5fb8d8b027d865ebc49b3ebdabccc01d5a9fcd944fc9",
            "a8a4e24d6d61a5f16d64581a9091cef13667098eff3a3edeaca7aceae1b6ab43", "ea06f780f7e084de83eff1a27121d65596dfa47e28683296055be0be024e7d30",
            "06f9099e223e062a02729a5623917778ee6142339b92855d4801a403096e8ee9", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt181-frontier", "a42f03f3c226dff7d21151902a87308d8e2c7c1f740f5ff16881e3d4e2afbae3",
            "1d983625055af441be88959598692d71e6801340e3ee187c13002a775de4fd64", "16735e7b9d742b22774a5fb8d8b027d865ebc49b3ebdabccc01d5a9fcd944fc9",
            "a8a4e24d6d61a5f16d64581a9091cef13667098eff3a3edeaca7aceae1b6ab43", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt182-frontier", "12a88b1378e91a2c617e6f9ae2d8cfce434b20613f93dec313af43c136c96273",
            "7ba570518c11f2c1eef44491d36b13d1bd81ea6613e83f3f02f79ba4724100fb", "a42f03f3c226dff7d21151902a87308d8e2c7c1f740f5ff16881e3d4e2afbae3",
            "1d983625055af441be88959598692d71e6801340e3ee187c13002a775de4fd64", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt183-frontier", "b7700890aa3af0196973380dccc84d855200a9717b65ce45527f6820c161aef4",
            "2a2aa8266ee8d1286766d7980e31c0154e81e17c464a598e7e077cc225ab56c7", "12a88b1378e91a2c617e6f9ae2d8cfce434b20613f93dec313af43c136c96273",
            "7ba570518c11f2c1eef44491d36b13d1bd81ea6613e83f3f02f79ba4724100fb", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt184-frontier", "80b1016c10d81c860fa5318548795b5c4b387193eabb0b35a5a7cdb1369e52f5",
            "ee91d077a112e561748a23d96b640fd4778ded6ba3a858af5d117a882e12b3e4", "16735e7b9d742b22774a5fb8d8b027d865ebc49b3ebdabccc01d5a9fcd944fc9",
            "a8a4e24d6d61a5f16d64581a9091cef13667098eff3a3edeaca7aceae1b6ab43", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt185-frontier", "4caea596f4fd06e16723039ab7ec20de26c6fa2988ff6bc24e2ee4721351c6e8",
            "f0224dc13d53574f19b70c8e5235754c446cb2cb720248faa9988063761524e5", "80b1016c10d81c860fa5318548795b5c4b387193eabb0b35a5a7cdb1369e52f5",
            "ee91d077a112e561748a23d96b640fd4778ded6ba3a858af5d117a882e12b3e4", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt186-frontier", "ce2b8c6ff601aa016ab7b52bf7961ecc819ab83d5b1a3c317eff3ff801e087bf",
            "28c9711faa1fd914ab0aa740ba2c3c0ff7e98b4195d31e9b5b989684fe124df8", "4caea596f4fd06e16723039ab7ec20de26c6fa2988ff6bc24e2ee4721351c6e8",
            "f0224dc13d53574f19b70c8e5235754c446cb2cb720248faa9988063761524e5", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt187-frontier", "320fcfd88c0fd2cbe2e75f5b2fbc1e79b6bbb40bc4f5ceebb3d11cd1e416950c",
            "4913cf0bc5380ca194212749ac5504947756151d1be35dcd9290e0d214722af5", "ce2b8c6ff601aa016ab7b52bf7961ecc819ab83d5b1a3c317eff3ff801e087bf",
            "28c9711faa1fd914ab0aa740ba2c3c0ff7e98b4195d31e9b5b989684fe124df8", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt188-frontier", "fc1f2903273b99cfa918e201a4fe9efcda9804fa747abeadce9e98dfac7b99a3",
            "732a79e70d2c5b834cb8f9e8bcffec8504e3b515f764e69d371b91a59faca8e3", "ce2b8c6ff601aa016ab7b52bf7961ecc819ab83d5b1a3c317eff3ff801e087bf",
            "28c9711faa1fd914ab0aa740ba2c3c0ff7e98b4195d31e9b5b989684fe124df8", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt189-frontier", "b5a89108c9cc69e8254a55ee4c3a227e4524e7a3b4a3f1ed58f40dca019476d9",
            "acc9ecc55a91720384eac9de8a79dc492e1de288294d32775111b049559d410b", "fc1f2903273b99cfa918e201a4fe9efcda9804fa747abeadce9e98dfac7b99a3",
            "732a79e70d2c5b834cb8f9e8bcffec8504e3b515f764e69d371b91a59faca8e3", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt190-frontier", "d25bd48fb64c271b0807a87bbaf54e9836d0eb0575d7d396cc74233e4408ca92",
            "3d0f6025b262603b9218815e00cdceab495d3637fd5ca5218d9d67b8438f79dc", "b5a89108c9cc69e8254a55ee4c3a227e4524e7a3b4a3f1ed58f40dca019476d9",
            "acc9ecc55a91720384eac9de8a79dc492e1de288294d32775111b049559d410b", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt191-frontier", "8eb29a9995c7a4de91865f4ee6cd7596525e983bd60e9e31aab01b8e5d8d6ccc",
            "3113bb0f24de3f8c06b5f132872b58e96ad0c4b8af8270f70ae60575de04ec97", "d25bd48fb64c271b0807a87bbaf54e9836d0eb0575d7d396cc74233e4408ca92",
            "3d0f6025b262603b9218815e00cdceab495d3637fd5ca5218d9d67b8438f79dc", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt192-frontier", "578a01278f776f7e0a89a00ba08031e1337014f4242970433e7513e881a3504d",
            "aa33e3c1c4439a4c87bc903b458e4546de2574cbe6d106ab2b1a9bcdca4ce41d", "8eb29a9995c7a4de91865f4ee6cd7596525e983bd60e9e31aab01b8e5d8d6ccc",
            "3113bb0f24de3f8c06b5f132872b58e96ad0c4b8af8270f70ae60575de04ec97", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt193-frontier", "339f0e6ce7e899e31e36195ccc16e793a7be5578d6ce86de1f2090e646e9c638",
            "7b461693f3173842bfce43398abb95a5ab0679308ddaf7cce8b7fa8c9c2f4fb5", "578a01278f776f7e0a89a00ba08031e1337014f4242970433e7513e881a3504d",
            "aa33e3c1c4439a4c87bc903b458e4546de2574cbe6d106ab2b1a9bcdca4ce41d", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt194-frontier", "2198386f3bfa50504171ef75f89bc85fca22eea3564b67309c07b27029802a7f",
            "ae0a450ccde22e9dfeeb5b9cbd417461273d9ebbbc49e9297d43871aedb8336b", "339f0e6ce7e899e31e36195ccc16e793a7be5578d6ce86de1f2090e646e9c638",
            "7b461693f3173842bfce43398abb95a5ab0679308ddaf7cce8b7fa8c9c2f4fb5", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt195-frontier", "4318d4632a1c65531eb39b6b90bc3218aac590569069ad74729efc4f459be158",
            "84beefd1295b5ec8c7b58f9b858940a6c499e030e92b66b29a99a3419d187cd8", "2198386f3bfa50504171ef75f89bc85fca22eea3564b67309c07b27029802a7f",
            "ae0a450ccde22e9dfeeb5b9cbd417461273d9ebbbc49e9297d43871aedb8336b", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt196-frontier", "61a3ec29f37c2f1c660d96d28d9df9ec71479e4bf755bb88fbfc8ac4f1e33004",
            "8768d613ce82f7552c4c153039cfe65a0e67ae69365d7d07366ac3c81772b5ff", "4318d4632a1c65531eb39b6b90bc3218aac590569069ad74729efc4f459be158",
            "84beefd1295b5ec8c7b58f9b858940a6c499e030e92b66b29a99a3419d187cd8", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt197-frontier", "fb281004868855cd4cc6b512b9ebd7b2ff7baf1de182b31e4efa7b1bf9b1c2d8",
            "dc36a6550cd9ac6a110a2328e3fb4a9b4a29b77e0c6e89f3309b77cabd986676", "61a3ec29f37c2f1c660d96d28d9df9ec71479e4bf755bb88fbfc8ac4f1e33004",
            "8768d613ce82f7552c4c153039cfe65a0e67ae69365d7d07366ac3c81772b5ff", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt198-frontier", "5d8227b49de6a9c4019f675d3b1c4fc1d4ca34ba38386d269064d8436dfa3348",
            "5e763034ec284ff06b57e9caa11c2af92f3a2ea1548046b43c819f2149d32895", "fb281004868855cd4cc6b512b9ebd7b2ff7baf1de182b31e4efa7b1bf9b1c2d8",
            "dc36a6550cd9ac6a110a2328e3fb4a9b4a29b77e0c6e89f3309b77cabd986676", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt199-frontier", "6922d5017db51248cb63deaba073d9fefb1075a0a1f4092456e4d0033899502a",
            "efb4570139f17f49dbcca6853958c66c849b696df3a04f23af9b85a9ab7fb5d4", "5d8227b49de6a9c4019f675d3b1c4fc1d4ca34ba38386d269064d8436dfa3348",
            "5e763034ec284ff06b57e9caa11c2af92f3a2ea1548046b43c819f2149d32895", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt200-frontier", "0f0e046cbf7df3bdb7d1b581964316a1d1e13006d39cdb6a95287f737729e375",
            "ba41ae145696be9f6a0293fbefe30c5fa6c82a573394f135a10e40813438b796", "6922d5017db51248cb63deaba073d9fefb1075a0a1f4092456e4d0033899502a",
            "efb4570139f17f49dbcca6853958c66c849b696df3a04f23af9b85a9ab7fb5d4", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt201-frontier", "7d1f7863b57ddc811ec89c101af2b94e74d0a9c03af559fbf7be9abce0b67ca0",
            "8499fb4b5373f436f19c92f7e0e1b23770d9eea229b887fd5bb101b1392f172c", "0f0e046cbf7df3bdb7d1b581964316a1d1e13006d39cdb6a95287f737729e375",
            "ba41ae145696be9f6a0293fbefe30c5fa6c82a573394f135a10e40813438b796", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt202-frontier", "4fe90a9b24346ec2d1caa89163cd747429024ba28714d11c9d06848b9f35cf7a",
            "6c6c137481f062eef61679774222ca2c85233573f67835ddb66121de04d3931f", "7d1f7863b57ddc811ec89c101af2b94e74d0a9c03af559fbf7be9abce0b67ca0",
            "8499fb4b5373f436f19c92f7e0e1b23770d9eea229b887fd5bb101b1392f172c", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt203-frontier", "15f13bc5de3cdda23cc1c09bc4745fb2794e1761cba7d019fd0654226610c574",
            "2c9563a90705ac9d54fecae93e410f7e97cdc02a7b4e31ba375990b6385aae2a", "4fe90a9b24346ec2d1caa89163cd747429024ba28714d11c9d06848b9f35cf7a",
            "6c6c137481f062eef61679774222ca2c85233573f67835ddb66121de04d3931f", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt204-frontier", "c11e2681bea5137112a1e75f10a22d849676b8201834605cbb3970fd58ff8207",
            "1ce7078b4b11a1e228eb7515cd5a1b192a248cdb31750b27e0428240068cd0a9", "15f13bc5de3cdda23cc1c09bc4745fb2794e1761cba7d019fd0654226610c574",
            "2c9563a90705ac9d54fecae93e410f7e97cdc02a7b4e31ba375990b6385aae2a", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt205-frontier", "87b6e0b8cc7ff976f1aeba663862e10451ea4c2207039878a2e2a877ae78ab32",
            "d7d2d0a4df50140b42e3daea5a52f7021c5b2ec36f49f154338aa95217262cf6", "c11e2681bea5137112a1e75f10a22d849676b8201834605cbb3970fd58ff8207",
            "1ce7078b4b11a1e228eb7515cd5a1b192a248cdb31750b27e0428240068cd0a9", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt206-frontier", "d9022e3a6b54801d57f25791c48a7f96a0982ecac4f85e7c2222252387ca515f",
            "528b21847128332504267df066c207495eb81995f62b2ca29b6f77cd898d390d", "87b6e0b8cc7ff976f1aeba663862e10451ea4c2207039878a2e2a877ae78ab32",
            "d7d2d0a4df50140b42e3daea5a52f7021c5b2ec36f49f154338aa95217262cf6", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt207-frontier", "850b04dcf4bf19d4e956d3d92d528570f176414d8c564a783a46cc745435b0e8",
            "4ad279b548900bb1925dba25c54ee684716f5aacd2ae19981e0d97a36bd9a341", "d9022e3a6b54801d57f25791c48a7f96a0982ecac4f85e7c2222252387ca515f",
            "528b21847128332504267df066c207495eb81995f62b2ca29b6f77cd898d390d", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt208-frontier", "682abde174ed6f33510299f5cebe2463d3edf255e8a3138cf3121b5da459fc67",
            "e130f55466def3873a67ddd7f90627fc35982a44535a6ce00aa9d32c97f71c77", "850b04dcf4bf19d4e956d3d92d528570f176414d8c564a783a46cc745435b0e8",
            "4ad279b548900bb1925dba25c54ee684716f5aacd2ae19981e0d97a36bd9a341", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt209-frontier", "78926821a3599b0ce5876270e4ba7ea25b67c6b02bc5dd4fd47d8f28d7bae1fd",
            "5a01b4eee2da2e2f2a31826ca08e3f0323d0840db29e7b2d0fe276413bae93f6", "682abde174ed6f33510299f5cebe2463d3edf255e8a3138cf3121b5da459fc67",
            "e130f55466def3873a67ddd7f90627fc35982a44535a6ce00aa9d32c97f71c77", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt210-frontier", "e0c1e283efa553faf1a28b0522fea24bcad53a1049e825343b9b2d428c2232dd",
            "1b3e69af37d227a55e2819536e4deab9183ccc693fd8113bbcad4f92647a5fed", "78926821a3599b0ce5876270e4ba7ea25b67c6b02bc5dd4fd47d8f28d7bae1fd",
            "5a01b4eee2da2e2f2a31826ca08e3f0323d0840db29e7b2d0fe276413bae93f6", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt211-frontier", "f7dbd979265cd123ceebb14a51ecf035df494152f1ced7eee8f5cc7eb0693455",
            "0c790cec94f75c0b95b1c443ee8c699bc9a3479504ab237f09b30c4a7485224a", "e0c1e283efa553faf1a28b0522fea24bcad53a1049e825343b9b2d428c2232dd",
            "1b3e69af37d227a55e2819536e4deab9183ccc693fd8113bbcad4f92647a5fed", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt212-frontier", "63108810c992960fc30c7d969eb5abfc3806c0683b46ef91ba71646c1a20a531",
            "3250497512f5ca62c7bd8db5f18c927ad5848828d6c8b00bbfbc1985f8ab79ab", "f7dbd979265cd123ceebb14a51ecf035df494152f1ced7eee8f5cc7eb0693455",
            "0c790cec94f75c0b95b1c443ee8c699bc9a3479504ab237f09b30c4a7485224a", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt213-frontier", "32bf0565d291b1912a375f582da062931d7734d12412e2b0236a1b9e197b87f6",
            "7776d4bd7c1f7d8dcf73279945b8e92234d679d795487ffebfd46cfdced7e335", "63108810c992960fc30c7d969eb5abfc3806c0683b46ef91ba71646c1a20a531",
            "3250497512f5ca62c7bd8db5f18c927ad5848828d6c8b00bbfbc1985f8ab79ab", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt214-frontier", "1153efe3b47370601de67fe1492d0d863d86c4e3d49d1a4fb40586091d010b22",
            "f8537cc3691df0e339dd97b0ffcf8e9ae0493170aa1cb042de281f1fddc7849c", "32bf0565d291b1912a375f582da062931d7734d12412e2b0236a1b9e197b87f6",
            "7776d4bd7c1f7d8dcf73279945b8e92234d679d795487ffebfd46cfdced7e335", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt215-frontier", "b3d7778bc64ee1eb42730fa335add04f13be06196106a87919e7bf3bb8ea64b2",
            "4166eaa97343b28d04c7dacdaa551eadff29db805dc48fcb0e1926609a10afb1", "1153efe3b47370601de67fe1492d0d863d86c4e3d49d1a4fb40586091d010b22",
            "f8537cc3691df0e339dd97b0ffcf8e9ae0493170aa1cb042de281f1fddc7849c", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt216-frontier", "9e282767d0c589dfbcdcae540a919cecf9647a67a7bb6744423bd6c8f6fbe985",
            "445639a1cdd0690e1325fded6c88a68bc828ec0764dfb255295711d9b77408aa", "b3d7778bc64ee1eb42730fa335add04f13be06196106a87919e7bf3bb8ea64b2",
            "4166eaa97343b28d04c7dacdaa551eadff29db805dc48fcb0e1926609a10afb1", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt217-frontier", "dbb55a15047f0dd47d83cd8eb5a14ddb3ac8f3ef1c85c9a74df7f992ecc8e77b",
            "3d0b345ec49c27b5e0563f07b821f3ec7589ad766976c9c044016fec8effcd9d", "9e282767d0c589dfbcdcae540a919cecf9647a67a7bb6744423bd6c8f6fbe985",
            "445639a1cdd0690e1325fded6c88a68bc828ec0764dfb255295711d9b77408aa", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt218-frontier", "cdaa9d872e43681677312fc2ce63455a3c006b2cd6fed065acf6f522a78757c8",
            "e8d28aa749711d7450bdfbda5bc2a7dc15c93eb16c9a542b2ab30e72628bd1b1", "dbb55a15047f0dd47d83cd8eb5a14ddb3ac8f3ef1c85c9a74df7f992ecc8e77b",
            "3d0b345ec49c27b5e0563f07b821f3ec7589ad766976c9c044016fec8effcd9d", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt219-frontier", "3c90abbb396413501ba8871a85c2b1deba7fc5007d305fd5978d0b6d1f30c9eb",
            "968a0774be667119c1620e4bf95c6d2e36fbc23997e2a2d2daa06b5ae78b50b3", "cdaa9d872e43681677312fc2ce63455a3c006b2cd6fed065acf6f522a78757c8",
            "e8d28aa749711d7450bdfbda5bc2a7dc15c93eb16c9a542b2ab30e72628bd1b1", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt220-frontier", "5da4d45cb2298fa7b1c09289023cde9b70edc84e16841338dd80768645240330",
            "9e646c3b4e988719622637116bffd33d66eb375cb96221aeed22646044dd88b0", "3c90abbb396413501ba8871a85c2b1deba7fc5007d305fd5978d0b6d1f30c9eb",
            "968a0774be667119c1620e4bf95c6d2e36fbc23997e2a2d2daa06b5ae78b50b3", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt221-frontier", "c4b075030ca6ae2292e261ae10e5c8585d0d58e0b1c301b894daac327d69f576",
            "d756b95ef32fd7b0723633e887baaea1dcd36404917c807ab1f350a3673ebadb", "5da4d45cb2298fa7b1c09289023cde9b70edc84e16841338dd80768645240330",
            "9e646c3b4e988719622637116bffd33d66eb375cb96221aeed22646044dd88b0", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt222-frontier", "d71cda789f148e7ad63ad05bf51a21334ed0bb2cf0c30588e3843976a84c33a6",
            "940257baa1a68d24123e6e58b8256e8a871f02b675648662ae3dc87f29225592", "c4b075030ca6ae2292e261ae10e5c8585d0d58e0b1c301b894daac327d69f576",
            "d756b95ef32fd7b0723633e887baaea1dcd36404917c807ab1f350a3673ebadb", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt223-frontier", "7304b84de51ced4cbd877bd1ea3bc431be4877ba5a42e7cc08ad33a04d921dcd",
            "5c63e9b94e3df9305c888abec8ba39be6c4689779f93aa05a33f0196e1d34bc8", "d71cda789f148e7ad63ad05bf51a21334ed0bb2cf0c30588e3843976a84c33a6",
            "940257baa1a68d24123e6e58b8256e8a871f02b675648662ae3dc87f29225592", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt224-frontier", "caad7651eb5d569d19c10dd33706de11d19dcc58f8ecb900c4cddea748198e20",
            "0d4417b8ecf3a03e3fddf2bf5b75faf1aac48128c15b6b84637dc4f0efb28f5b", "7304b84de51ced4cbd877bd1ea3bc431be4877ba5a42e7cc08ad33a04d921dcd",
            "5c63e9b94e3df9305c888abec8ba39be6c4689779f93aa05a33f0196e1d34bc8", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt225-frontier", "f27ce6b3a370b57259f27a88d05c348862c996a25148043f70af70733c646256",
            "ce7c05004a16c000e300216983a416fb57d515390c6b17dc045f2bcf5daece95", "caad7651eb5d569d19c10dd33706de11d19dcc58f8ecb900c4cddea748198e20",
            "0d4417b8ecf3a03e3fddf2bf5b75faf1aac48128c15b6b84637dc4f0efb28f5b", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt226-frontier", "6ed5699c3d3c756fcec55f9f49db31a67edb21def545388525af6afa9c350e4b",
            "3d4446af87b021058812c1c9993ac557da37b9ccf5b1a738a51232049902bd18", "f27ce6b3a370b57259f27a88d05c348862c996a25148043f70af70733c646256",
            "ce7c05004a16c000e300216983a416fb57d515390c6b17dc045f2bcf5daece95", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt227-frontier", "9d5a70b48e454441e80bc02ef2bc343521a639e91940444758e865a95360ae8d",
            "adc10aca6324498ee777cf458d697a27510e3b7fb0571db5cbd30e683e5163e3", "6ed5699c3d3c756fcec55f9f49db31a67edb21def545388525af6afa9c350e4b",
            "3d4446af87b021058812c1c9993ac557da37b9ccf5b1a738a51232049902bd18", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt228-frontier", "d2d8e23752aafd86d2bd17b04b2ae1e4c894a46893e6340f4cbd119e5d1338c8",
            "2785ec3d219c62b0928a529dd7cff8d2b3a0b581b95dbf77bb172b77e9f06bd8", "9d5a70b48e454441e80bc02ef2bc343521a639e91940444758e865a95360ae8d",
            "adc10aca6324498ee777cf458d697a27510e3b7fb0571db5cbd30e683e5163e3", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt229-frontier", "38880f3d8bbf4c49db73a0cba24fbfd29fc26cd5ece9a77a967e450c4e2abc03",
            "b9ba07f3df67a2493b3a70fda612a14ffb7d9e16cf971536de164378e3161328", "d2d8e23752aafd86d2bd17b04b2ae1e4c894a46893e6340f4cbd119e5d1338c8",
            "2785ec3d219c62b0928a529dd7cff8d2b3a0b581b95dbf77bb172b77e9f06bd8", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt230-frontier", "b4dae72ac0710ecd1bbb35ee1afc34a3a6777114cce4d1ca4aec3a97273f323d",
            "96d732fbe1b270e40cc6198d617a6d1293313e331d1bbad370163567f7d072ba", "38880f3d8bbf4c49db73a0cba24fbfd29fc26cd5ece9a77a967e450c4e2abc03",
            "b9ba07f3df67a2493b3a70fda612a14ffb7d9e16cf971536de164378e3161328", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt231-frontier", "7c9bdd9aea0bdc58a53518019fd9073e14c2e330d83ebdcc420ec92a9b0a7c6a",
            "ec2a3090d3e23c63bec51bb7f98da833a7933f77b731ca13feddf2567bc86cca", "b4dae72ac0710ecd1bbb35ee1afc34a3a6777114cce4d1ca4aec3a97273f323d",
            "96d732fbe1b270e40cc6198d617a6d1293313e331d1bbad370163567f7d072ba", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt232-frontier", "2106dab8dc83eed1ea8e96f43e25cc7e466bdb26afb56d838b35eac130d40c28",
            "bb3e26fbed56e51eecd73ff4a3219f9b632e24766efd5b5e219109f3a6862f25", "7c9bdd9aea0bdc58a53518019fd9073e14c2e330d83ebdcc420ec92a9b0a7c6a",
            "ec2a3090d3e23c63bec51bb7f98da833a7933f77b731ca13feddf2567bc86cca", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt233-frontier", "59c58a62a0d2161f45cd97074080a0764a1cda9ae01978363e494a05684accf1",
            "f47c132deb310c398588a6a23b0bd8901389cde32c227ec34914e8060306418b", "2106dab8dc83eed1ea8e96f43e25cc7e466bdb26afb56d838b35eac130d40c28",
            "bb3e26fbed56e51eecd73ff4a3219f9b632e24766efd5b5e219109f3a6862f25", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt234-frontier", "abe4a26601a72b21b759f091700bdd988fc3caaeab42c29e29484b523e52893a",
            "f21fa807aea6a0826084c7e432f59b5df574288825eb71908b0b3e75b24d084e", "59c58a62a0d2161f45cd97074080a0764a1cda9ae01978363e494a05684accf1",
            "f47c132deb310c398588a6a23b0bd8901389cde32c227ec34914e8060306418b", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt235-frontier", "1f6c8adb3ce962363c9d418fb26022dd4f2a7c468158ea6e9ba5be1c6fdd6577",
            "ec317eac9f33fa3db593756044e848076c0035870659cb1d99bfdda7ebef6358", "abe4a26601a72b21b759f091700bdd988fc3caaeab42c29e29484b523e52893a",
            "f21fa807aea6a0826084c7e432f59b5df574288825eb71908b0b3e75b24d084e", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt236-frontier", "4d199a64806605e6ceab55aca8f1801e1ca88a922ded4c9c39770b8d1b66ef0e",
            "30f94cadffb96c8aa1698e8371a3211b63f90d8e26e0c6751b13a7e515294c15", "abe4a26601a72b21b759f091700bdd988fc3caaeab42c29e29484b523e52893a",
            "f21fa807aea6a0826084c7e432f59b5df574288825eb71908b0b3e75b24d084e", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt237-frontier", "1110a91017aadeb1879d5da34e1b68fe8c4c29abcdc7809a5174f1858c59924b",
            "55c8d68759af6f0b165fe9f0830a220514f40553f229deac6158901230500908", "1f6c8adb3ce962363c9d418fb26022dd4f2a7c468158ea6e9ba5be1c6fdd6577",
            "ec317eac9f33fa3db593756044e848076c0035870659cb1d99bfdda7ebef6358", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt238-frontier", "047feb509e1a51d55f66bde9868d61a99a773f3ea5159813464c62580400fd73",
            "ee3769b05fff7c1eff9f15422de8449363e1cd555e0b0e1c4c5c2f8d62ac3b3e", "4d199a64806605e6ceab55aca8f1801e1ca88a922ded4c9c39770b8d1b66ef0e",
            "30f94cadffb96c8aa1698e8371a3211b63f90d8e26e0c6751b13a7e515294c15", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt239-frontier", "79bb8a5af39bd20867d950f97e578aab06326e88ae7b7dae749964c4c7e7558e",
            "80ec894884a26a90f75a4b6164eb5e4512a0d147881b7d943e568eeb42ab6ead", "1110a91017aadeb1879d5da34e1b68fe8c4c29abcdc7809a5174f1858c59924b",
            "55c8d68759af6f0b165fe9f0830a220514f40553f229deac6158901230500908", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt240-frontier", "d04bb136b8e31f5d5ceec3d89e5c8cc542f7bfc7690bb86a9aabb508fb9e1279",
            "53a9bb4736edd5c10bdbcb39feff1f0e41e729f563b8cc9686f4e6c781132c63", "047feb509e1a51d55f66bde9868d61a99a773f3ea5159813464c62580400fd73",
            "ee3769b05fff7c1eff9f15422de8449363e1cd555e0b0e1c4c5c2f8d62ac3b3e", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt241-frontier", "6fb64f06518063feb0bad3fc34a9448baf95bb23bf95289d468e8f88271f2a12",
            "f1261cd0918f065a17d13ca8df5f1b89934e75bf62d61b2373f746a4f69502ec", "79bb8a5af39bd20867d950f97e578aab06326e88ae7b7dae749964c4c7e7558e",
            "80ec894884a26a90f75a4b6164eb5e4512a0d147881b7d943e568eeb42ab6ead", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt242-frontier", "844f7a61c7836abf101107b016dcc083fb4079e69604ea9515f668e1e8b0d2c2",
            "389fe3fc1c784333b3c93f8465d5df756b1b365f77161ef1322c78139cb95f1b", "d04bb136b8e31f5d5ceec3d89e5c8cc542f7bfc7690bb86a9aabb508fb9e1279",
            "53a9bb4736edd5c10bdbcb39feff1f0e41e729f563b8cc9686f4e6c781132c63", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt243-frontier", "a22a70e1dfdb58f926a7afbb9e8865ea9d7a73bf4cdecf05e9f5c7ab5b79ed8b",
            "85b71dba5e66d7f717409b50fad223dae3966e4d402ca433d805f83caca67b36", "844f7a61c7836abf101107b016dcc083fb4079e69604ea9515f668e1e8b0d2c2",
            "389fe3fc1c784333b3c93f8465d5df756b1b365f77161ef1322c78139cb95f1b", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-alt244-frontier", "ad5589ab138c114cc1a3ef53d67c1494a03e949f9d1d1f0c0920f88389d17649",
            "1c3f0f8a7d6ff3666900987dcf3ad639c9ebaa00f9b908ac74a32e6cdce20948", "a22a70e1dfdb58f926a7afbb9e8865ea9d7a73bf4cdecf05e9f5c7ab5b79ed8b",
            "85b71dba5e66d7f717409b50fad223dae3966e4d402ca433d805f83caca67b36", [], "20261030");
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-south-frontier", "74414bf83dfcffd33d78aeb967a1e7d903be13bb7fb11d0545f94689600e17b7",
            "85784318f33ce81684993e56507cc3f4351cbc31399ba886dc89bdab9c904021",
            "3f9e2384d8effd3388525b4bb7a099237183daa1bd46e5ae4f6654bf99aa7b88",
            "4645f8266d513a99c2c5e94c639f7e531833c6e7312df22423e01b9e051ba01f", []);
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-south2-frontier", "afb658af011a69475a10b7564dbf786455549fe3633204ffcabdd15cfdfab89c",
            "7d8d07ce44a87f99877ba7483115340ed59435860303e6cdaa4871754109d9e9",
            "74414bf83dfcffd33d78aeb967a1e7d903be13bb7fb11d0545f94689600e17b7",
            "85784318f33ce81684993e56507cc3f4351cbc31399ba886dc89bdab9c904021", []);
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-southwest3-frontier", "b002bb8ea5d5f643e9b6414bd5728ce08984fd87b43367ee0bce2bf9eadac17c",
            "5ce7ebaa4d411e4c4a87663c4b11e508ad8299d6060ecbe78f8d4e7c26d90e8b",
            "afb658af011a69475a10b7564dbf786455549fe3633204ffcabdd15cfdfab89c",
            "7d8d07ce44a87f99877ba7483115340ed59435860303e6cdaa4871754109d9e9", []);
        CheckLevelFiveSeedFrontier(games[1], "search-corridor-southwest3-approach-frontier", "43e9e1c86f97b9bbe6a4672c3d5ba9661b29555749aaa556797346615358564b",
            "e3225f5c8dc9e3252df8a400c9da01895e638f6af00403d6036ca76cde961bd0",
            "b002bb8ea5d5f643e9b6414bd5728ce08984fd87b43367ee0bce2bf9eadac17c",
            "5ce7ebaa4d411e4c4a87663c4b11e508ad8299d6060ecbe78f8d4e7c26d90e8b", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-room-east4-frontier", "5e93fd0070fbd533debb591deec781efb7ec1f4afbda97cd4c00181ec7ad7450",
            "d054d7365cf63626244fc43dce5ca83212527fecceed51a564c49b5e4b1b7673",
            "9f983f38450f2e15fc6eeb84f2a19bebfcd8462d252819be1ebcc1389c989468",
            "5e17aae6690ce442076860f27b07e8f5cff1fb0513597c4c1b1b93cda115aea9", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-room-east5-frontier", "fadc6f9285abf533c2c7279538e7c52ade63b8f646a7063813d93396bd7a7fa3",
            "c47af484146063231c6e479260f8600b1b26d7d032f8a1eb5c4446354aba7dcc",
            "5e93fd0070fbd533debb591deec781efb7ec1f4afbda97cd4c00181ec7ad7450",
            "d054d7365cf63626244fc43dce5ca83212527fecceed51a564c49b5e4b1b7673", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-room-east6-frontier", "44abdb5c3c956ed6264a81e20f6350fdfafc9302f48ccbf23721ae545074db03",
            "54663f7e21b968b9a6972cab5e43a0b300a6c1a0e9cc558f660450769be9493a",
            "fadc6f9285abf533c2c7279538e7c52ade63b8f646a7063813d93396bd7a7fa3",
            "c47af484146063231c6e479260f8600b1b26d7d032f8a1eb5c4446354aba7dcc", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-room-east7-frontier", "d13aaa12936eac116033e074c83cfc494c67ac0d140731739a8be09fbc3af163",
            "5bcd31abe6e4d49f481a061d41c69ae9dc0477c5f4d1464bc45dd467bb13c300",
            "44abdb5c3c956ed6264a81e20f6350fdfafc9302f48ccbf23721ae545074db03",
            "54663f7e21b968b9a6972cab5e43a0b300a6c1a0e9cc558f660450769be9493a", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-room-east8-frontier", "95702b00e6b9ad89925daf2e5edbc835690f35b535c73ff786f0842fa21f0be8",
            "2e70e21e1aaccd3b535624128aa80f6f8b23cc321990cc865ee54e0afbf28b49",
            "d13aaa12936eac116033e074c83cfc494c67ac0d140731739a8be09fbc3af163",
            "5bcd31abe6e4d49f481a061d41c69ae9dc0477c5f4d1464bc45dd467bb13c300", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-room-east9-frontier", "ad1f6d618ac3d53881a729d43cc4b79baeeb0b6930b157afa80aecce5bb147fd",
            "c4f8ab0b50839a49af762032f28a6f9a632e7c712383e205f71da4f62931940f",
            "95702b00e6b9ad89925daf2e5edbc835690f35b535c73ff786f0842fa21f0be8",
            "2e70e21e1aaccd3b535624128aa80f6f8b23cc321990cc865ee54e0afbf28b49", [], "20261029");
        CheckLevelFiveSeedFrontier(games[1], "search-room-east10-frontier", "43ff39f4416a8694c9e79d6e462c699f6f30ff8d3ee150e97d33dd28f4472d46",
            "7822eb6150838fee8c9ed6e1056673ea37c459b5781aae1d853cb8697bc52def",
            "ad1f6d618ac3d53881a729d43cc4b79baeeb0b6930b157afa80aecce5bb147fd",
            "c4f8ab0b50839a49af762032f28a6f9a632e7c712383e205f71da4f62931940f", [], "20261029");
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-generated-level-movement-oracle.json.gz"));
        if (Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))) != FixtureHash)
            throw new InvalidDataException("C2 generated-level movement fixture bytes changed.");
        using var file = File.OpenRead(path);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        string scenePath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-generated-scenes-oracle.json.gz"));
        if (Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(scenePath))) != GeneratedSceneFixtureHash)
            throw new InvalidDataException("C2 generated-scene fixture bytes changed.");
        using var sceneFile = File.OpenRead(scenePath);
        using var sceneGzip = new GZipStream(sceneFile, CompressionMode.Decompress);
        using var sceneOracle = JsonDocument.Parse(sceneGzip);
        if (games[1].Sha256 != SourceHash || root.GetProperty("sourceSha256").GetString() != SourceHash)
            throw new InvalidDataException("C2 generated-level movement fixture targets a different executable.");
        if (root.GetProperty("resultSha256").GetString() != "f1394f8c910b57beaf321a126cf43d0c27c1785b53f35dab394dfc645beac1c5")
            throw new InvalidDataException("C2 generated-level movement fixture result digest changed.");
        JsonElement handlerSlice = root.GetProperty("instructionSlices").GetProperty("commonCreatureHandler");
        byte[] handlerCode = games[1].Data(games[1].Segments[handlerSlice.GetProperty("segmentIndex").GetInt32()]);
        int handlerOffset = handlerSlice.GetProperty("offset").GetInt32();
        int handlerLength = handlerSlice.GetProperty("length").GetInt32();
        if (Convert.ToHexStringLower(SHA256.HashData(handlerCode.AsSpan(handlerOffset, handlerLength))) !=
            handlerSlice.GetProperty("sha256").GetString())
            throw new InvalidDataException("C2 common creature handler instruction slice changed.");
        JsonElement trapSlice = root.GetProperty("instructionSlices").GetProperty("trapDispatcher");
        byte[] trapCode = games[1].Data(games[1].Segments[trapSlice.GetProperty("segmentIndex").GetInt32()]);
        int trapOffset = trapSlice.GetProperty("offset").GetInt32();
        int trapLength = trapSlice.GetProperty("length").GetInt32();
        if (Convert.ToHexStringLower(SHA256.HashData(trapCode.AsSpan(trapOffset, trapLength))) !=
            trapSlice.GetProperty("sha256").GetString())
            throw new InvalidDataException("C2 trap dispatcher instruction slice changed.");

        JsonElement initial = root.GetProperty("initial");
        byte[] initialData = Convert.FromHexString(initial.GetProperty("dataSegment").GetString()!);
        if (initialData.Length != 65536 || ItemStore.Word(initialData, 0x0096) != 5 ||
            ItemStore.Word(initialData, 0x4fd2) == 0 ||
            root.GetProperty("traces").GetArrayLength() != 8 ||
            root.GetProperty("traces").EnumerateArray().Any(trace => trace.GetProperty("nativeReturn").GetInt32() != 1))
            throw new InvalidDataException("C2 native generated-level movement capture is incomplete.");
        Dictionary<ushort, byte[]> initialRecords = ReadAllocations(initial.GetProperty("allocations"));
        JsonElement firstTrace = root.GetProperty("traces")[0];
        (string Handler, byte Species)[] nativeHandlers = firstTrace.GetProperty("handlerCalls").EnumerateArray()
            .Where(call => call.GetProperty("handler").GetString() != "dispatch")
            .Select(call => (call.GetProperty("handler").GetString()!, call.GetProperty("species").GetByte())).ToArray();
        if (!nativeHandlers.SequenceEqual(new[] { ("common", (byte)35), ("default", (byte)83),
                ("default", (byte)19), ("default", (byte)12), ("common", (byte)53),
                ("default", (byte)3), ("default", (byte)31), ("common", (byte)47),
                ("default", (byte)106) }))
            throw new InvalidDataException("C2 generated-level actor handler dispatch differs from the native trace.");
        byte[] firstData = Convert.FromHexString(firstTrace.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> firstRecords = ReadAllocations(firstTrace.GetProperty("allocations"));
        ushort schedulerHandle = ItemStore.Word(initialData, 0x4fd2);
        ushort[] actorHandles = Enumerable.Range(0, 9)
            .Select(index => ItemStore.Word(initialRecords[schedulerHandle], 4 + index * 2)).ToArray();
        byte[] creatureDefinitions = games[1].Data(games[1].Segments[15]);
        byte[] terrainDefinitions = games[1].Data(games[1].Segments[17]);
        foreach (ushort handle in actorHandles.Where(handle => initialRecords[handle][1] is >= 35 and <= 58))
        {
            byte[] actor = initialRecords[handle].ToArray();
            uint random = ItemStore.Read32(firstData, 0x4fca);
            if (!EpisodeTwoCreatureMovementRules.TryRunCommonClockOnlyTurn(firstData, actor,
                    creatureDefinitions, terrainDefinitions, ref random) || !actor.AsSpan().SequenceEqual(firstRecords[handle]))
                throw new InvalidDataException("C2 common actor unseen clock sync differs from the native first-action trace.");
        }
        JsonElement secondActorTrace = root.GetProperty("dueSequence")[5];
        Dictionary<ushort, byte[]> beforeDueActors = ReadAllocations(root.GetProperty("dueSequence")[4].GetProperty("allocations"));
        Dictionary<ushort, byte[]> dueActors = ReadAllocations(secondActorTrace.GetProperty("allocations"));
        ushort type53Handle = actorHandles.Single(handle => initialRecords[handle][1] == 53);
        byte[] dueCommonActor = beforeDueActors[type53Handle].ToArray();
        uint dueRandom = ItemStore.Read32(Convert.FromHexString(secondActorTrace.GetProperty("dataSegment").GetString()!), 0x4fca);
        if (EpisodeTwoCreatureMovementRules.TryRunCommonClockOnlyTurn(
                Convert.FromHexString(secondActorTrace.GetProperty("dataSegment").GetString()!), dueCommonActor,
                creatureDefinitions, terrainDefinitions, ref dueRandom) || !dueCommonActor.AsSpan().SequenceEqual(beforeDueActors[type53Handle]) ||
            dueActors[type53Handle][22] == beforeDueActors[type53Handle][22])
            throw new InvalidDataException("C2 due active common actor did not refuse clock-only synchronization.");
        if (ItemStore.Word(initialData, 0x3d0a) != 1 || ItemStore.Word(firstData, 0x3d0a) != 26 ||
            !initialData.AsSpan(0x4fca, 4).SequenceEqual(firstData.AsSpan(0x4fca, 4)) ||
            initialRecords.Count != firstRecords.Count ||
            ItemStore.Word(initialRecords[schedulerHandle], 0) != 9)
            throw new InvalidDataException("C2 generated-level movement clock, RNG or actor-list evidence differs from the native trace.");
        int changedClocks = 0;
        foreach (ushort handle in actorHandles)
        {
            byte[] before = initialRecords[handle];
            byte[] after = firstRecords[handle];
            if (!before.AsSpan(22, 2).SequenceEqual(after.AsSpan(22, 2)))
                throw new InvalidDataException("C2 generated-level movement unexpectedly moved an actor in the first native trace.");
            if (!before.AsSpan(14, 4).SequenceEqual(after.AsSpan(14, 4)))
            {
                changedClocks++;
                if (ItemStore.Word(before, 14) is not (51 or 63) || ItemStore.Word(after, 14) != 26)
                    throw new InvalidDataException("C2 generated-level movement actor clock differs from the first native scheduler trace.");
            }
        }
        if (changedClocks != 6)
            throw new InvalidDataException("C2 generated-level movement first native scheduler trace no longer updates six actor clocks.");
        JsonElement dueSequence = root.GetProperty("dueSequence");
        if (dueSequence.GetArrayLength() != 8)
            throw new InvalidDataException("C2 generated-level movement actor-turn sequence is incomplete.");
        string[] branchSummaries = ["", "3672:53x1,3cda:53x3",
            "3672:19x1,3672:83x1,3abe:19x1,3abe:83x1,3cda:19x1,3cda:83x2,5078:19x1,5078:83x1",
            "3672:53x1,3cda:53x3",
            "3672:31x1,3986:83x1,3abe:31x1,3abe:83x1,3cda:31x1,3cda:83x3,5078:31x1,5078:83x1",
            "3672:19x1,3672:53x1,3abe:19x1,3abe:53x1,3cda:19x1,3cda:53x3,5078:19x1,5078:53x1",
            "3986:83x1,3abe:83x1,3cda:83x1,5078:83x1",
            "3986:53x1,3abe:53x1,3cda:53x1,5078:53x1"];
        for (int index = 0; index < branchSummaries.Length; index++)
        {
            string actual = string.Join(',', dueSequence[index].GetProperty("branchCalls").EnumerateArray()
                .GroupBy(call => $"{call.GetProperty("routine").GetString()}:{call.GetProperty("species").GetByte()}")
                .OrderBy(group => group.Key, StringComparer.Ordinal)
                .Select(group => $"{group.Key}x{group.Count()}"));
            if (actual != branchSummaries[index])
                throw new InvalidDataException($"C2 generated-level actor branch trace differs at due step {index + 1}.");
        }
        ReadOnlySpan<ushort> actions = [1, 1, 3, 3, 5, 5, 7, 7];
        ReadOnlySpan<byte> playerXs = [59, 59, 60, 61, 61, 61, 60, 59];
        ReadOnlySpan<byte> playerYs = [31, 30, 30, 30, 31, 32, 32, 32];
        ReadOnlySpan<uint> playerClocks = [26, 51, 76, 101, 126, 151, 176, 201];
        ReadOnlySpan<uint> randomStates = [0xa2ed986c, 0xa930d9d3, 0xd57a4986, 0x5cfb6275,
            0x9bc2c8b2, 0x81f0e89e, 0x81f0e89e, 0x81f0e89e];
        var activeActorStates = new Dictionary<byte, (byte[] X, byte[] Y, uint[] Clock)>
        {
            [83] = ([20, 20, 20, 20, 21, 21, 22, 22], [8, 8, 9, 9, 10, 10, 11, 11], [51, 51, 101, 101, 151, 151, 201, 201]),
            [19] = ([31, 31, 30, 30, 30, 31, 31, 31], [29, 29, 29, 29, 29, 30, 30, 30], [72, 72, 143, 143, 143, 214, 214, 214]),
            [53] = ([45, 45, 45, 45, 45, 45, 45, 45], [28, 28, 28, 28, 28, 29, 29, 30], [26, 76, 76, 126, 126, 176, 176, 226]),
            [31] = ([42, 42, 42, 42, 42, 42, 42, 42], [15, 15, 15, 15, 16, 16, 16, 16], [101, 101, 101, 101, 201, 201, 201, 201]),
        };
        for (int index = 0; index < dueSequence.GetArrayLength(); index++)
        {
            JsonElement step = dueSequence[index];
            byte[] stepData = Convert.FromHexString(step.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> stepRecords = ReadAllocations(step.GetProperty("allocations"));
            if (step.GetProperty("nativeReturn").GetInt32() != 1 || step.GetProperty("action").GetUInt16() != actions[index] ||
                stepData[0x4e23] != playerXs[index] || stepData[0x4e22] != playerYs[index] ||
                BinaryPrimitives.ReadUInt32LittleEndian(stepData.AsSpan(0x3d0a)) != playerClocks[index] ||
                BinaryPrimitives.ReadUInt32LittleEndian(stepData.AsSpan(0x4fca)) != randomStates[index] ||
                stepRecords.Count != initialRecords.Count)
                throw new InvalidDataException("C2 generated-level movement or type-0x35 actor turn differs from the native sequence.");
            foreach (ushort handle in actorHandles)
            {
                byte[] before = initialRecords[handle], current = stepRecords[handle];
                byte type = before[1];
                byte expectedX, expectedY;
                uint expectedClock;
                if ((before[10] & 1) == 0)
                {
                    expectedX = before[23]; expectedY = before[22]; expectedClock = playerClocks[index];
                }
                else if (activeActorStates.TryGetValue(type, out var expected))
                {
                    expectedX = expected.X[index]; expectedY = expected.Y[index]; expectedClock = expected.Clock[index];
                }
                else throw new InvalidDataException($"C2 generated-level movement fixture has an unrecovered active actor type {type}.");
                if (current[23] != expectedX || current[22] != expectedY ||
                    BinaryPrimitives.ReadUInt32LittleEndian(current.AsSpan(14)) != expectedClock)
                    throw new InvalidDataException($"C2 generated-level movement actor type {type} differs from the native route at step {index + 1}.");
            }
        }
        void CompareMove(JsonElement trace, byte[] sourceData, Dictionary<ushort, byte[]> sourceRecords,
            bool compareGeneratedScene = false, bool? expectedMoved = null,
            bool ignoreLocalAllocPointerTable = false, bool compareGameplayHash = false)
        {
            byte[] nativeData = compareGameplayHash ? [] : Convert.FromHexString(trace.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> nativeRecords = ReadAllocations(trace.GetProperty("allocations"));
            byte[] data = sourceData.ToArray();
            Dictionary<ushort, byte[]> records = sourceRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            ushort playerHandle = ItemStore.Word(data, 0x4ef0);
            var player = new RecoveredEpisodeTwoNewPlayer(data, playerHandle, records);
            var mapObjects = new Dictionary<byte, byte[]>();
            var objectHandles = new Dictionary<byte, ushort>();
            for (int index = 1; index <= byte.MaxValue; index++)
            {
                ushort handle = ItemStore.Word(data, 0x4a66 + index * 2);
                if (handle != 0 && records.TryGetValue(handle, out byte[]? record))
                {
                    objectHandles.Add((byte)index, handle);
                    mapObjects.Add((byte)index, record);
                }
            }
            var world = new RecoveredEpisodeTwoStartWorld(player, (short)ItemStore.Word(data, 0x0388),
                (short)ItemStore.Word(data, 0x038a), new(data[0x4e23], data[0x4e22]), mapObjects, objectHandles);
            var session = new EpisodeTwoStartSession(games[1], world, importedPartOne: false, showPartOneStory: false);
            EpisodeTwoMoveResult result;
            try { result = session.Move(trace.GetProperty("action").GetUInt16()); }
            catch (NotSupportedException exception)
            {
                throw new InvalidDataException($"C2 generated-level movement level {ItemStore.Word(sourceData, 0x0096)} action {trace.GetProperty("action").GetUInt16()} reached an unrecovered managed actor path.", exception);
            }
            byte[] managedData = session.World.Player.Data;
            JsonElement[] userCalls = trace.GetProperty("userCalls").EnumerateArray().ToArray();
            bool hasDrawingCalls = userCalls.Select(call => call.GetProperty("name").GetString())
                .SequenceEqual(["SETRECT", "INVALIDATERECT"]);
            if (hasDrawingCalls)
            {
                JsonElement[] arguments = userCalls[0].GetProperty("arguments").EnumerateArray().ToArray();
                if (arguments[4].GetUInt16() < 0x8000 || arguments[4].GetUInt16() > 0xfff8 ||
                    arguments[5].GetUInt16() != 0xd000 ||
                    trace.TryGetProperty("minimumStackPointer", out JsonElement minimumStackPointer) &&
                    arguments[4].GetUInt16() < minimumStackPointer.GetInt32())
                    throw new InvalidDataException("C2 generated-level SetRect no longer targets the isolated native stack buffer.");
            }
            bool gameplayRecordsMatch = session.World.Player.Items.Count == nativeRecords.Count && nativeRecords.All(pair =>
                session.World.Player.Items.TryGetValue(pair.Key, out byte[]? current) &&
                (current.AsSpan().SequenceEqual(pair.Value) || hasDrawingCalls && IsViewBuffer(sourceData, pair.Key)));
            bool moved = expectedMoved ?? true;
            // ItemStore compares the new handles logically; only this captured native LocalAlloc pointer table lacks a C# byte mirror.
            bool dataMatches = compareGameplayHash
                ? Convert.ToHexStringLower(SHA256.HashData(managedData.AsSpan(0, 0x6000)
                    .ToArray().Concat(managedData.AsSpan(0x7000, 0x6000).ToArray()).ToArray())) ==
                  trace.GetProperty("gameplayDataSha256").GetString()
                : ignoreLocalAllocPointerTable
                ? managedData.AsSpan(0, 0x6000).SequenceEqual(nativeData.AsSpan(0, 0x6000)) &&
                  managedData.AsSpan(0x7000, 0x6000).SequenceEqual(nativeData.AsSpan(0x7000, 0x6000))
                : managedData.AsSpan(0, 0xD000).SequenceEqual(nativeData.AsSpan(0, 0xD000));
            if (trace.GetProperty("nativeReturn").GetInt32() != (moved ? 1 : 0) || result.Moved != moved ||
                !dataMatches || !gameplayRecordsMatch)
            {
                IEnumerable<int> comparedData = ignoreLocalAllocPointerTable
                    ? Enumerable.Range(0, 0x6000).Concat(Enumerable.Range(0x7000, 0x6000))
                    : Enumerable.Range(0, 0xD000);
                int firstDataDifference = dataMatches ? -1 : compareGameplayHash ? -2 : comparedData
                    .First(index => managedData[index] != nativeData[index]);
                ushort[] recordDifferences = nativeRecords.Keys.Where(handle =>
                    !session.World.Player.Items.TryGetValue(handle, out byte[]? current) ||
                    !(current.AsSpan().SequenceEqual(nativeRecords[handle]) ||
                      hasDrawingCalls && IsViewBuffer(sourceData, handle))).Take(8).ToArray();
                throw new InvalidDataException($"C2 generated-level {ItemStore.Word(sourceData, 0x0096)} movement action {trace.GetProperty("action").GetUInt16()} differs from native gameplay state (expectedMoved={moved}, actualMoved={result.Moved}, nativeReturn={trace.GetProperty("nativeReturn").GetInt32()}, firstDataDifference={firstDataDifference:X4}:{(firstDataDifference < 0 ? "" : $"{managedData[firstDataDifference]:x2}!={nativeData[firstDataDifference]:x2}")}, managedRecords={session.World.Player.Items.Count}, nativeRecords={nativeRecords.Count}, differingHandles={string.Join(",", recordDifferences.Select(handle => $"{handle:x4}"))}).");
            }
            if (compareGeneratedScene)
            {
                JsonElement frame = FindGeneratedSceneFrame(sceneOracle.RootElement, session.World);
                CompareGeneratedScene(session.Scene(), frame, session.World);
            }
        }
        foreach (JsonElement trace in root.GetProperty("traces").EnumerateArray())
        {
            byte[] nativeData = Convert.FromHexString(trace.GetProperty("dataSegment").GetString()!);
            if (ItemStore.Word(nativeData, 0x3d0a) != 26 ||
                !initialData.AsSpan(0x4fca, 4).SequenceEqual(nativeData.AsSpan(0x4fca, 4)) ||
                ReadAllocations(trace.GetProperty("allocations")).Count != initialRecords.Count)
                throw new InvalidDataException("C2 independent level-five movement trace has an unexpected clock, RNG or heap count.");
            CompareMove(trace, initialData, initialRecords, compareGeneratedScene: true);
        }
        string seededMovementPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-generated-level-seed-movement-20261028-oracle.json.gz"));
        byte[] seededMovementBytes = File.ReadAllBytes(seededMovementPath);
        if (Convert.ToHexStringLower(SHA256.HashData(seededMovementBytes)) !=
            "fbcfb3d54585c142a4ce9de5e18d07e24a6cae5fb8676b9d2fac2aa0279899b1")
            throw new InvalidDataException("C2 independent level-five seed-movement fixture bytes changed.");
        using (var seededMovementFile = new MemoryStream(seededMovementBytes))
        using (var seededMovementGzip = new GZipStream(seededMovementFile, CompressionMode.Decompress))
        using (var seededMovementOracle = JsonDocument.Parse(seededMovementGzip))
        {
            JsonElement seededFixture = seededMovementOracle.RootElement;
            if (seededFixture.GetProperty("sourceSha256").GetString() != SourceHash ||
                seededFixture.GetProperty("builderFixtureSha256").GetString() !=
                    "644506a68c4ccc43edd618f42be0ca60438ffba5a36088a23c799dfc6fcab779" ||
                seededFixture.GetProperty("resultSha256").GetString() !=
                    "897e488455e4835ed9477f2587ecf4332ff79606b3a8b134a40576ea8b303f34" ||
                seededFixture.GetProperty("trace").GetProperty("resultSha256").GetString() !=
                    "70396ce88b5a1523db40203c033197e6681435f20612624f03734d7500abe2dd" ||
                seededFixture.GetProperty("trace").GetProperty("handlerCalls").GetArrayLength() != 18 ||
                seededFixture.GetProperty("trace").GetProperty("randomCalls").GetArrayLength() != 0)
                throw new InvalidDataException("C2 independent level-five seed-movement fixture provenance changed.");
            JsonElement seedSource = seededFixture.GetProperty("source");
            byte[] seedData = Convert.FromHexString(seedSource.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> seedRecords = ReadAllocations(seedSource.GetProperty("allocations"));
            CompareMove(seededFixture.GetProperty("trace"), seedData, seedRecords);
            Console.WriteLine("PASS C2 independent level-five seed movement: action1 and all nine actor dispatches match native state and heap.");

            string followupPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
                "CastleOfTheWinds/evidence/ghidra/episode-2-generated-level-seed-followup-20261028-oracle.json.gz"));
            byte[] followupBytes = File.ReadAllBytes(followupPath);
            if (Convert.ToHexStringLower(SHA256.HashData(followupBytes)) !=
                "984338783a2d90e2d74e0c56dd9152dfe024f91537c26fb038d1f5cf4a7d2a6b")
                throw new InvalidDataException("C2 independent level-five follow-up fixture bytes changed.");
            using var followupStream = new MemoryStream(followupBytes);
            using var followupGzip = new GZipStream(followupStream, CompressionMode.Decompress);
            using var followupOracle = JsonDocument.Parse(followupGzip);
            JsonElement followupFixture = followupOracle.RootElement;
            if (followupFixture.GetProperty("sourceSha256").GetString() != SourceHash ||
                followupFixture.GetProperty("builderFixtureSha256").GetString() !=
                    "644506a68c4ccc43edd618f42be0ca60438ffba5a36088a23c799dfc6fcab779" ||
                followupFixture.GetProperty("firstMoveFixtureSha256").GetString() !=
                    "fbcfb3d54585c142a4ce9de5e18d07e24a6cae5fb8676b9d2fac2aa0279899b1" ||
                followupFixture.GetProperty("firstMoveResultSha256").GetString() !=
                    seededFixture.GetProperty("trace").GetProperty("resultSha256").GetString() ||
                followupFixture.GetProperty("branches").GetArrayLength() != 8)
                throw new InvalidDataException("C2 independent level-five follow-up fixture provenance changed.");
            JsonElement followupSource = followupFixture.GetProperty("source");
            byte[] followupSourceData = Convert.FromHexString(followupSource.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> followupSourceRecords = ReadAllocations(followupSource.GetProperty("allocations"));
            Dictionary<ushort, byte[]> firstMoveRecords = ReadAllocations(
                seededFixture.GetProperty("trace").GetProperty("allocations"));
            if (!followupSourceData.AsSpan().SequenceEqual(Convert.FromHexString(
                    seededFixture.GetProperty("trace").GetProperty("dataSegment").GetString()!)) ||
                followupSourceRecords.Count != firstMoveRecords.Count || firstMoveRecords.Any(pair =>
                    !followupSourceRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException("C2 independent level-five follow-up source differs from the first-move result.");
            JsonElement[] followupBranches = followupFixture.GetProperty("branches").EnumerateArray().ToArray();
            int movedFollowups = 0, actorCalls = 0, randomCalls = 0;
            for (int index = 0; index < followupBranches.Length; index++)
            {
                JsonElement branch = followupBranches[index];
                if (branch.GetProperty("action").GetUInt16() != index + 1 ||
                    branch.GetProperty("minimumStackPointer").GetInt32() < 0xce08)
                    throw new InvalidDataException("C2 independent level-five follow-up action or native stack evidence changed.");
                bool moved = branch.GetProperty("nativeReturn").GetInt32() == 1;
                if (moved) movedFollowups++;
                actorCalls += branch.GetProperty("trace").GetProperty("handlerCalls").GetArrayLength();
                randomCalls += branch.GetProperty("trace").GetProperty("randomCalls").GetArrayLength();
                CompareMove(branch, followupSourceData, followupSourceRecords, expectedMoved: moved,
                    ignoreLocalAllocPointerTable: true);
            }
            if (movedFollowups != 5 || actorCalls != 90 || randomCalls != 5)
                throw new InvalidDataException("C2 independent level-five follow-up actor or RNG coverage changed.");
            Console.WriteLine("PASS C2 independent level-five seed follow-up: all eight native directions match; five moves dispatch nine actors, three wall stops leave state unchanged.");

            JsonElement[] thirdFrontiers = followupFixture.GetProperty("thirdFrontiers").EnumerateArray().ToArray();
            if (thirdFrontiers.Length != 5)
                throw new InvalidDataException("C2 independent level-five third-action frontier count changed.");
            int thirdMoved = 0, thirdActorCalls = 0, thirdRandomCalls = 0;
            foreach (JsonElement frontier in thirdFrontiers)
            {
                ushort secondAction = frontier.GetProperty("secondAction").GetUInt16();
                JsonElement parent = followupBranches.Single(branch => branch.GetProperty("action").GetUInt16() == secondAction);
                if (parent.GetProperty("nativeReturn").GetInt32() != 1 ||
                    !frontier.GetProperty("source").GetProperty("dataSegment").GetString()!.Equals(
                        parent.GetProperty("dataSegment").GetString(), StringComparison.Ordinal))
                    throw new InvalidDataException($"C2 independent level-five third frontier after action{secondAction} differs from its second-action result.");
                byte[] frontierData = Convert.FromHexString(frontier.GetProperty("source").GetProperty("dataSegment").GetString()!);
                Dictionary<ushort, byte[]> frontierRecords = ReadAllocations(frontier.GetProperty("source").GetProperty("allocations"));
                Dictionary<ushort, byte[]> parentRecords = ReadAllocations(parent.GetProperty("allocations"));
                if (frontierRecords.Count != parentRecords.Count || parentRecords.Any(pair =>
                        !frontierRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                    throw new InvalidDataException($"C2 independent level-five third-action heap after action{secondAction} differs from its second-action result.");
                JsonElement[] thirdBranches = frontier.GetProperty("branches").EnumerateArray().ToArray();
                if (thirdBranches.Length != 8)
                    throw new InvalidDataException($"C2 independent level-five third frontier after action{secondAction} is incomplete.");
                for (int index = 0; index < thirdBranches.Length; index++)
                {
                    JsonElement branch = thirdBranches[index];
                    if (branch.GetProperty("action").GetUInt16() != index + 1 ||
                        branch.GetProperty("minimumStackPointer").GetInt32() < 0xce08)
                        throw new InvalidDataException("C2 independent level-five third-action direction or stack evidence changed.");
                    bool moved = branch.GetProperty("nativeReturn").GetInt32() == 1;
                    if (moved) thirdMoved++;
                    thirdActorCalls += branch.GetProperty("trace").GetProperty("handlerCalls").GetArrayLength();
                    thirdRandomCalls += branch.GetProperty("trace").GetProperty("randomCalls").GetArrayLength();
                    CompareMove(branch, frontierData, frontierRecords, expectedMoved: moved,
                        ignoreLocalAllocPointerTable: true);
                }
            }
            if (thirdMoved != 34 || thirdActorCalls != 612 || thirdRandomCalls != 174)
                throw new InvalidDataException("C2 independent level-five third-action actor or RNG coverage changed.");
            Console.WriteLine("PASS C2 independent level-five seed third movement: all 40 native directions match across five successful second-action frontiers; 34 moves and six wall stops.");

            JsonElement[] fourthFrontiers = followupFixture.GetProperty("fourthFrontiers").EnumerateArray().ToArray();
            if (fourthFrontiers.Length != 34)
                throw new InvalidDataException("C2 independent level-five fourth-action frontier count changed.");
            int fourthOutcomes = 0, fourthMoved = 0, fourthActorCalls = 0, fourthRandomCalls = 0;
            foreach (JsonElement frontier in fourthFrontiers)
            {
                ushort secondAction = frontier.GetProperty("secondAction").GetUInt16();
                ushort thirdAction = frontier.GetProperty("thirdAction").GetUInt16();
                JsonElement thirdParentFrontier = thirdFrontiers.Single(candidate =>
                    candidate.GetProperty("secondAction").GetUInt16() == secondAction);
                JsonElement thirdParent = thirdParentFrontier.GetProperty("branches").EnumerateArray().Single(branch =>
                    branch.GetProperty("action").GetUInt16() == thirdAction);
                JsonElement source = frontier.GetProperty("source");
                if (thirdParent.GetProperty("nativeReturn").GetInt32() != 1 ||
                    !source.GetProperty("dataSegment").GetString()!.Equals(
                        thirdParent.GetProperty("dataSegment").GetString(), StringComparison.Ordinal))
                    throw new InvalidDataException($"C2 independent level-five fourth frontier after {secondAction}/{thirdAction} differs from its third-action result.");
                byte[] sourceData = Convert.FromHexString(source.GetProperty("dataSegment").GetString()!);
                Dictionary<ushort, byte[]> sourceRecords = ReadAllocations(source.GetProperty("allocations"));
                Dictionary<ushort, byte[]> parentRecords = ReadAllocations(thirdParent.GetProperty("allocations"));
                if (sourceRecords.Count != parentRecords.Count || parentRecords.Any(pair =>
                        !sourceRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                    throw new InvalidDataException($"C2 independent level-five fourth-action heap after {secondAction}/{thirdAction} differs from its third-action result.");
                JsonElement[] fourthBranches = frontier.GetProperty("branches").EnumerateArray().ToArray();
                if (fourthBranches.Length != 8)
                    throw new InvalidDataException($"C2 independent level-five fourth frontier after {secondAction}/{thirdAction} is incomplete.");
                for (int index = 0; index < fourthBranches.Length; index++)
                {
                    JsonElement branch = fourthBranches[index];
                    if (branch.GetProperty("action").GetUInt16() != index + 1 ||
                        branch.GetProperty("minimumStackPointer").GetInt32() < 0xce08)
                        throw new InvalidDataException("C2 independent level-five fourth-action direction or stack evidence changed.");
                    bool moved = branch.GetProperty("nativeReturn").GetInt32() == 1;
                    fourthOutcomes++;
                    if (moved) fourthMoved++;
                    fourthActorCalls += branch.GetProperty("trace").GetProperty("handlerCalls").GetArrayLength();
                    fourthRandomCalls += branch.GetProperty("trace").GetProperty("randomCalls").GetArrayLength();
                    CompareMove(branch, sourceData, sourceRecords, expectedMoved: moved,
                        ignoreLocalAllocPointerTable: true);
                }
            }
            if (fourthOutcomes != 272 || fourthMoved != 220 || fourthActorCalls != 3960 || fourthRandomCalls != 226)
                throw new InvalidDataException("C2 independent level-five fourth-action actor or RNG coverage changed.");
            Console.WriteLine("PASS C2 independent level-five seed fourth movement: all 272 native directions match across 34 successful third-action frontiers.");

            JsonElement[] fifthDataRanges = followupFixture.GetProperty("fifthGameplayDataRanges").EnumerateArray().ToArray();
            if (fifthDataRanges.Length != 2 || fifthDataRanges[0][0].GetInt32() != 0 ||
                fifthDataRanges[0][1].GetInt32() != 0x6000 || fifthDataRanges[1][0].GetInt32() != 0x7000 ||
                fifthDataRanges[1][1].GetInt32() != 0xD000)
                throw new InvalidDataException("C2 independent level-five fifth-action data ranges changed.");
            JsonElement[] fifthFrontiers = followupFixture.GetProperty("fifthFrontiers").EnumerateArray().ToArray();
            if (fifthFrontiers.Length != 220)
                throw new InvalidDataException("C2 independent level-five fifth-action frontier count changed.");
            int fifthOutcomes = 0, fifthMoved = 0, fifthActorCalls = 0, fifthRandomCalls = 0;
            foreach (JsonElement frontier in fifthFrontiers)
            {
                ushort secondAction = frontier.GetProperty("secondAction").GetUInt16();
                ushort thirdAction = frontier.GetProperty("thirdAction").GetUInt16();
                ushort fourthAction = frontier.GetProperty("fourthAction").GetUInt16();
                JsonElement fourthFrontier = fourthFrontiers.Single(candidate =>
                    candidate.GetProperty("secondAction").GetUInt16() == secondAction &&
                    candidate.GetProperty("thirdAction").GetUInt16() == thirdAction);
                JsonElement parent = fourthFrontier.GetProperty("branches").EnumerateArray().Single(branch =>
                    branch.GetProperty("action").GetUInt16() == fourthAction);
                byte[] sourceData = Convert.FromHexString(parent.GetProperty("dataSegment").GetString()!);
                Dictionary<ushort, byte[]> sourceRecords = ReadAllocations(parent.GetProperty("allocations"));
                if (parent.GetProperty("nativeReturn").GetInt32() != 1 ||
                    Convert.ToHexStringLower(SHA256.HashData(sourceData)) != frontier.GetProperty("sourceDataSha256").GetString())
                    throw new InvalidDataException($"C2 independent level-five fifth frontier after {secondAction}/{thirdAction}/{fourthAction} differs from its fourth-action result.");
                JsonElement[] fifthBranches = frontier.GetProperty("branches").EnumerateArray().ToArray();
                if (fifthBranches.Length != 8)
                    throw new InvalidDataException("C2 independent level-five fifth-action frontier is incomplete.");
                for (int index = 0; index < fifthBranches.Length; index++)
                {
                    JsonElement branch = fifthBranches[index];
                    if (branch.GetProperty("action").GetUInt16() != index + 1 ||
                        branch.GetProperty("minimumStackPointer").GetInt32() < 0xce08)
                        throw new InvalidDataException("C2 independent level-five fifth-action direction or stack evidence changed.");
                    bool moved = branch.GetProperty("nativeReturn").GetInt32() == 1;
                    fifthOutcomes++;
                    if (moved) fifthMoved++;
                    fifthActorCalls += branch.GetProperty("trace").GetProperty("handlerCalls").GetArrayLength();
                    fifthRandomCalls += branch.GetProperty("trace").GetProperty("randomCalls").GetArrayLength();
                    CompareMove(branch, sourceData, sourceRecords, expectedMoved: moved, compareGameplayHash: true);
                }
            }
            if (fifthOutcomes != 1760 || fifthMoved != 1520 || fifthActorCalls != 27360 || fifthRandomCalls != 6047)
                throw new InvalidDataException("C2 independent level-five fifth-action actor or RNG coverage changed.");
            Console.WriteLine("PASS C2 independent level-five seed fifth movement: all 1,760 native directions match across 220 successful fourth-action frontiers.");

            string sixthPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
                "CastleOfTheWinds/evidence/ghidra/episode-2-generated-level-seed-sixth-seventh-20261028-oracle.json.gz"));
            byte[] sixthBytes = File.ReadAllBytes(sixthPath);
            if (Convert.ToHexStringLower(SHA256.HashData(sixthBytes)) != "df7548688e47f410a7dabca4cb9deef2e115c01f1b87ff376f968ed09116c2ef")
                throw new InvalidDataException("C2 independent level-five sixth-action fixture bytes changed.");
            using var sixthStream = new MemoryStream(sixthBytes);
            using var sixthGzip = new GZipStream(sixthStream, CompressionMode.Decompress);
            using var sixthOracle = JsonDocument.Parse(sixthGzip);
            JsonElement sixthFixture = sixthOracle.RootElement;
            if (sixthFixture.GetProperty("sourceSha256").GetString() != SourceHash ||
                sixthFixture.GetProperty("resultSha256").GetString() != "e8ddceadf1b51d537cf015b6f99ee91f514e29f25a9f545aa2985902c7e66bd6" ||
                sixthFixture.GetProperty("builderFixtureSha256").GetString() != "644506a68c4ccc43edd618f42be0ca60438ffba5a36088a23c799dfc6fcab779" ||
                sixthFixture.GetProperty("firstMoveFixtureSha256").GetString() != "fbcfb3d54585c142a4ce9de5e18d07e24a6cae5fb8676b9d2fac2aa0279899b1")
                throw new InvalidDataException("C2 independent level-five sixth-action fixture provenance changed.");
            byte[] sixthSourceData = seedData;
            Dictionary<ushort, byte[]> sixthSourceRecords = seedRecords;
            JsonElement[] prefix = sixthFixture.GetProperty("prefix").EnumerateArray().ToArray();
            if (prefix.Length != 5) throw new InvalidDataException("C2 independent level-five sixth-action prefix is incomplete.");
            foreach (JsonElement step in prefix)
            {
                if (step.GetProperty("action").GetUInt16() != 1 || step.GetProperty("nativeReturn").GetInt32() != 1)
                    throw new InvalidDataException("C2 independent level-five sixth-action prefix changed.");
                CompareMove(step, sixthSourceData, sixthSourceRecords, ignoreLocalAllocPointerTable: true);
                sixthSourceData = Convert.FromHexString(step.GetProperty("dataSegment").GetString()!);
                sixthSourceRecords = ReadAllocations(step.GetProperty("allocations"));
            }
            if (!sixthSourceData.AsSpan().SequenceEqual(Convert.FromHexString(
                    sixthFixture.GetProperty("source").GetProperty("dataSegment").GetString()!)))
                throw new InvalidDataException("C2 independent level-five sixth-action source differs from its five-action prefix.");
            JsonElement[] sixthBranches = sixthFixture.GetProperty("branches").EnumerateArray().ToArray();
            if (sixthBranches.Length != 8) throw new InvalidDataException("C2 independent level-five sixth-action frontier is incomplete.");
            int sixthMoved = 0, sixthActorCalls = 0, sixthRandomCalls = 0;
            for (int index = 0; index < sixthBranches.Length; index++)
            {
                JsonElement branch = sixthBranches[index];
                if (branch.GetProperty("action").GetUInt16() != index + 1 ||
                    branch.GetProperty("minimumStackPointer").GetInt32() < 0xce08)
                    throw new InvalidDataException("C2 independent level-five sixth-action direction or stack evidence changed.");
                bool moved = branch.GetProperty("nativeReturn").GetInt32() == 1;
                if (moved) sixthMoved++;
                sixthActorCalls += branch.GetProperty("trace").GetProperty("handlerCalls").GetArrayLength();
                sixthRandomCalls += branch.GetProperty("trace").GetProperty("randomCalls").GetArrayLength();
                CompareMove(branch, sixthSourceData, sixthSourceRecords, expectedMoved: moved,
                    compareGameplayHash: true);
            }
            if (sixthMoved != 5 || sixthActorCalls != 90 || sixthRandomCalls != 15)
                throw new InvalidDataException("C2 independent level-five sixth-action actor or RNG coverage changed.");
            Console.WriteLine("PASS C2 independent level-five seed sixth movement: five-action north route and all eight next directions match native.");

            JsonElement seventhSource = sixthFixture.GetProperty("seventhSource");
            Dictionary<ushort, byte[]> seventhSourceRecords = ReadAllocations(seventhSource.GetProperty("allocations"));
            Dictionary<ushort, byte[]> sixthResultRecords = ReadAllocations(sixthBranches[0].GetProperty("allocations"));
            if (!Convert.FromHexString(seventhSource.GetProperty("dataSegment").GetString()!).AsSpan()
                    .SequenceEqual(Convert.FromHexString(sixthBranches[0].GetProperty("dataSegment").GetString()!)) ||
                seventhSourceRecords.Count != sixthResultRecords.Count || seventhSourceRecords.Any(pair =>
                    !sixthResultRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException("C2 independent level-five seventh-action source differs from sixth action1.");
            JsonElement[] seventhBranches = sixthFixture.GetProperty("seventhBranches").EnumerateArray().ToArray();
            if (seventhBranches.Length != 8) throw new InvalidDataException("C2 independent level-five seventh-action frontier is incomplete.");
            int seventhMoved = 0, seventhActorCalls = 0, seventhRandomCalls = 0;
            byte[] seventhSourceData = Convert.FromHexString(seventhSource.GetProperty("dataSegment").GetString()!);
            for (int index = 0; index < seventhBranches.Length; index++)
            {
                JsonElement branch = seventhBranches[index];
                if (branch.GetProperty("action").GetUInt16() != index + 1 ||
                    branch.GetProperty("minimumStackPointer").GetInt32() < 0xce08)
                    throw new InvalidDataException("C2 independent level-five seventh-action direction or stack evidence changed.");
                bool moved = branch.GetProperty("nativeReturn").GetInt32() == 1;
                if (moved) seventhMoved++;
                seventhActorCalls += branch.GetProperty("trace").GetProperty("handlerCalls").GetArrayLength();
                seventhRandomCalls += branch.GetProperty("trace").GetProperty("randomCalls").GetArrayLength();
                CompareMove(branch, seventhSourceData, seventhSourceRecords, expectedMoved: moved,
                    compareGameplayHash: true);
            }
            if (seventhMoved != 5 || seventhActorCalls != 90 || seventhRandomCalls != 25)
                throw new InvalidDataException("C2 independent level-five seventh-action actor or RNG evidence changed.");
            Console.WriteLine($"PASS C2 independent level-five seed seventh movement: all eight directions match native ({seventhMoved} moves, {seventhActorCalls} handler entries, {seventhRandomCalls} RNG calls).");

            JsonElement eighthSource = sixthFixture.GetProperty("eighthSource");
            Dictionary<ushort, byte[]> eighthSourceRecords = ReadAllocations(eighthSource.GetProperty("allocations"));
            Dictionary<ushort, byte[]> seventhResultRecords = ReadAllocations(seventhBranches[0].GetProperty("allocations"));
            if (!Convert.FromHexString(eighthSource.GetProperty("dataSegment").GetString()!).AsSpan()
                    .SequenceEqual(Convert.FromHexString(seventhBranches[0].GetProperty("dataSegment").GetString()!)) ||
                eighthSourceRecords.Count != seventhResultRecords.Count || eighthSourceRecords.Any(pair =>
                    !seventhResultRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException("C2 independent level-five eighth-action source differs from seventh action1.");
            JsonElement[] eighthBranches = sixthFixture.GetProperty("eighthBranches").EnumerateArray().ToArray();
            if (eighthBranches.Length != 8) throw new InvalidDataException("C2 independent level-five eighth-action frontier is incomplete.");
            int eighthMoved = 0, eighthActorCalls = 0, eighthRandomCalls = 0;
            byte[] eighthSourceData = Convert.FromHexString(eighthSource.GetProperty("dataSegment").GetString()!);
            for (int index = 0; index < eighthBranches.Length; index++)
            {
                JsonElement branch = eighthBranches[index];
                if (branch.GetProperty("action").GetUInt16() != index + 1 ||
                    branch.GetProperty("minimumStackPointer").GetInt32() < 0xce08)
                    throw new InvalidDataException("C2 independent level-five eighth-action direction or stack evidence changed.");
                bool moved = branch.GetProperty("nativeReturn").GetInt32() == 1;
                if (moved) eighthMoved++;
                eighthActorCalls += branch.GetProperty("trace").GetProperty("handlerCalls").GetArrayLength();
                eighthRandomCalls += branch.GetProperty("trace").GetProperty("randomCalls").GetArrayLength();
                CompareMove(branch, eighthSourceData, eighthSourceRecords, expectedMoved: moved,
                    compareGameplayHash: true);
            }
            if (eighthMoved != 5 || eighthActorCalls != 90 || eighthRandomCalls != 5)
                throw new InvalidDataException("C2 independent level-five eighth-action actor or RNG evidence changed.");
            Console.WriteLine($"PASS C2 independent level-five seed eighth movement: all eight directions match native ({eighthMoved} moves, {eighthActorCalls} handler entries, {eighthRandomCalls} RNG calls).");

            string ninthPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
                "CastleOfTheWinds/evidence/ghidra/episode-2-generated-level-seed-ninth-20261028-oracle.json.gz"));
            byte[] ninthBytes = File.ReadAllBytes(ninthPath);
            if (Convert.ToHexStringLower(SHA256.HashData(ninthBytes)) !=
                "7561c94d5329be63181a2fa6734a7e0304571e72ef6ab066419a0963cfcacd18")
                throw new InvalidDataException("C2 independent level-five ninth-action fixture bytes changed.");
            using var ninthStream = new MemoryStream(ninthBytes);
            using var ninthGzip = new GZipStream(ninthStream, CompressionMode.Decompress);
            using var ninthOracle = JsonDocument.Parse(ninthGzip);
            JsonElement ninthFixture = ninthOracle.RootElement;
            if (ninthFixture.GetProperty("sourceSha256").GetString() != SourceHash ||
                ninthFixture.GetProperty("parentFixtureSha256").GetString() !=
                    "df7548688e47f410a7dabca4cb9deef2e115c01f1b87ff376f968ed09116c2ef" ||
                ninthFixture.GetProperty("parentResultSha256").GetString() !=
                    "e8ddceadf1b51d537cf015b6f99ee91f514e29f25a9f545aa2985902c7e66bd6" ||
                ninthFixture.GetProperty("resultSha256").GetString() !=
                    "193dec6e084eb3fc079aa3092c897b1dbab957e1bf788eaa6e0a2270bd48f8a5")
                throw new InvalidDataException("C2 independent level-five ninth-action fixture provenance changed.");
            JsonElement ninthSource = ninthFixture.GetProperty("source");
            JsonElement eighthParent = sixthFixture.GetProperty("eighthBranches")[0].GetProperty("state");
            byte[] ninthSourceData = Convert.FromHexString(ninthSource.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> ninthSourceRecords = ReadAllocations(ninthSource.GetProperty("allocations"));
            Dictionary<ushort, byte[]> eighthParentRecords = ReadAllocations(eighthParent.GetProperty("allocations"));
            if (!ninthSourceData.AsSpan().SequenceEqual(Convert.FromHexString(
                    eighthParent.GetProperty("dataSegment").GetString()!)) ||
                ninthSourceRecords.Count != eighthParentRecords.Count || ninthSourceRecords.Any(pair =>
                    !eighthParentRecords.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException("C2 independent level-five ninth-action source differs from eighth action1.");
            JsonElement[] ninthBranches = ninthFixture.GetProperty("branches").EnumerateArray().ToArray();
            if (ninthBranches.Length != 8)
                throw new InvalidDataException("C2 independent level-five ninth-action frontier is incomplete.");
            int ninthMoved = 0, ninthActorCalls = 0, ninthRandomCalls = 0;
            foreach (JsonElement branch in ninthBranches)
            {
                if (branch.GetProperty("action").GetUInt16() is < 1 or > 8 ||
                    branch.GetProperty("minimumStackPointer").GetInt32() < 0xce08)
                    throw new InvalidDataException("C2 independent level-five ninth-action direction or stack evidence changed.");
                bool moved = branch.GetProperty("nativeReturn").GetInt32() == 1;
                if (moved) ninthMoved++;
                ninthActorCalls += branch.GetProperty("trace").GetProperty("handlerCalls").GetArrayLength();
                ninthRandomCalls += branch.GetProperty("trace").GetProperty("randomCalls").GetArrayLength();
                CompareMove(branch, ninthSourceData, ninthSourceRecords, expectedMoved: moved,
                    compareGameplayHash: true);
            }
            if (ninthMoved != 3 || ninthActorCalls != 54 || ninthRandomCalls != 18)
                throw new InvalidDataException("C2 independent level-five ninth-action actor or RNG evidence changed.");
            Console.WriteLine("PASS C2 independent level-five seed ninth movement: all eight directions match native (three moves, 54 handler entries, 18 RNG calls).");

            string tenthPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
                "CastleOfTheWinds/evidence/ghidra/episode-2-generated-level-seed-tenth-20261028-oracle.json.gz"));
            byte[] tenthBytes = File.ReadAllBytes(tenthPath);
            if (Convert.ToHexStringLower(SHA256.HashData(tenthBytes)) !=
                "7763e35fd00a75e95dcfd425aba8ff65093044515a47b8970b49c6763b321a16")
                throw new InvalidDataException("C2 independent level-five tenth-action fixture bytes changed.");
            using var tenthStream = new MemoryStream(tenthBytes);
            using var tenthGzip = new GZipStream(tenthStream, CompressionMode.Decompress);
            using var tenthOracle = JsonDocument.Parse(tenthGzip);
            JsonElement tenthFixture = tenthOracle.RootElement;
            if (tenthFixture.GetProperty("sourceSha256").GetString() != SourceHash ||
                tenthFixture.GetProperty("parentFixtureSha256").GetString() !=
                    "7561c94d5329be63181a2fa6734a7e0304571e72ef6ab066419a0963cfcacd18" ||
                tenthFixture.GetProperty("parentResultSha256").GetString() !=
                    "193dec6e084eb3fc079aa3092c897b1dbab957e1bf788eaa6e0a2270bd48f8a5" ||
                tenthFixture.GetProperty("resultSha256").GetString() !=
                    "b98fbbe0913d354c289a73d1895e13dad7b5e18764c19b27d45cc7494d3aca3a")
                throw new InvalidDataException("C2 independent level-five tenth-action fixture provenance changed.");
            JsonElement[] tenthFrontiers = tenthFixture.GetProperty("frontiers").EnumerateArray().ToArray();
            JsonElement[] successfulNinthBranches = ninthBranches.Where(branch =>
                branch.GetProperty("nativeReturn").GetInt32() == 1).ToArray();
            if (tenthFrontiers.Length != successfulNinthBranches.Length)
                throw new InvalidDataException("C2 independent level-five tenth-action frontier count changed.");
            int tenthOutcomes = 0, tenthMoved = 0, tenthActorCalls = 0, tenthRandomCalls = 0;
            for (int frontierIndex = 0; frontierIndex < tenthFrontiers.Length; frontierIndex++)
            {
                JsonElement frontier = tenthFrontiers[frontierIndex];
                JsonElement parentBranch = successfulNinthBranches[frontierIndex];
                if (frontier.GetProperty("parentAction").GetUInt16() != parentBranch.GetProperty("action").GetUInt16())
                    throw new InvalidDataException("C2 independent level-five tenth-action frontier order changed.");
                JsonElement source = frontier.GetProperty("source");
                byte[] sourceData = Convert.FromHexString(source.GetProperty("dataSegment").GetString()!);
                byte[] parentData = Convert.FromHexString(parentBranch.GetProperty("dataSegment").GetString()!);
                Dictionary<ushort, byte[]> sourceRecords = ReadAllocations(source.GetProperty("allocations"));
                Dictionary<ushort, byte[]> parentRecords = ReadAllocations(parentBranch.GetProperty("allocations"));
                if (!sourceData.AsSpan().SequenceEqual(parentData) || sourceRecords.Count != parentRecords.Count ||
                    sourceRecords.Any(pair => !parentRecords.TryGetValue(pair.Key, out byte[]? record) ||
                        !record.AsSpan().SequenceEqual(pair.Value)))
                    throw new InvalidDataException("C2 independent level-five tenth-action source differs from its ninth-action result.");
                JsonElement[] branches = frontier.GetProperty("branches").EnumerateArray().ToArray();
                if (branches.Length != 8)
                    throw new InvalidDataException("C2 independent level-five tenth-action frontier is incomplete.");
                for (int branchIndex = 0; branchIndex < branches.Length; branchIndex++)
                {
                    JsonElement branch = branches[branchIndex];
                    if (branch.GetProperty("action").GetUInt16() != branchIndex + 1 ||
                        branch.GetProperty("minimumStackPointer").GetInt32() < 0xce08)
                        throw new InvalidDataException("C2 independent level-five tenth-action direction or stack evidence changed.");
                    bool moved = branch.GetProperty("nativeReturn").GetInt32() == 1;
                    tenthOutcomes++;
                    if (moved) tenthMoved++;
                    tenthActorCalls += branch.GetProperty("trace").GetProperty("handlerCalls").GetArrayLength();
                    tenthRandomCalls += branch.GetProperty("trace").GetProperty("randomCalls").GetArrayLength();
                    CompareMove(branch, sourceData, sourceRecords, expectedMoved: moved, compareGameplayHash: true);
                }
            }
            if (tenthOutcomes != 24 || tenthMoved != 18 || tenthActorCalls != 324 || tenthRandomCalls != 18)
                throw new InvalidDataException("C2 independent level-five tenth-action actor or RNG evidence changed.");
            Console.WriteLine("PASS C2 independent level-five seed tenth movement: all 24 directions match across the three successful ninth-action frontiers.");

            string eleventhPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
                "CastleOfTheWinds/evidence/ghidra/episode-2-generated-level-seed-eleventh-20261028-oracle.json.gz"));
            byte[] eleventhBytes = File.ReadAllBytes(eleventhPath);
            if (Convert.ToHexStringLower(SHA256.HashData(eleventhBytes)) !=
                "2282ddbfa0ef39684697ce43806100b645f31b7d3d5f6126972598b1ea5472ad")
                throw new InvalidDataException("C2 independent level-five eleventh-action fixture bytes changed.");
            using var eleventhStream = new MemoryStream(eleventhBytes);
            using var eleventhGzip = new GZipStream(eleventhStream, CompressionMode.Decompress);
            using var eleventhOracle = JsonDocument.Parse(eleventhGzip);
            JsonElement eleventhFixture = eleventhOracle.RootElement;
            if (eleventhFixture.GetProperty("sourceSha256").GetString() != SourceHash ||
                eleventhFixture.GetProperty("parentFixtureSha256").GetString() !=
                    "7763e35fd00a75e95dcfd425aba8ff65093044515a47b8970b49c6763b321a16" ||
                eleventhFixture.GetProperty("parentResultSha256").GetString() !=
                    "b98fbbe0913d354c289a73d1895e13dad7b5e18764c19b27d45cc7494d3aca3a" ||
                eleventhFixture.GetProperty("resultSha256").GetString() !=
                    "40603cbfda0686f5285c41979e3440dbad19036cbebe6cdf6fc7c51a413027c6")
                throw new InvalidDataException("C2 independent level-five eleventh-action fixture provenance changed.");
            var successfulTenthBranches = tenthFrontiers.SelectMany(frontier =>
                frontier.GetProperty("branches").EnumerateArray()
                    .Where(branch => branch.GetProperty("nativeReturn").GetInt32() == 1)
                    .Select(branch => (ParentAction: frontier.GetProperty("parentAction").GetUInt16(), Branch: branch)))
                .ToArray();
            JsonElement[] eleventhFrontiers = eleventhFixture.GetProperty("frontiers").EnumerateArray().ToArray();
            if (eleventhFrontiers.Length != successfulTenthBranches.Length)
                throw new InvalidDataException("C2 independent level-five eleventh-action frontier count changed.");
            int eleventhOutcomes = 0, eleventhMoved = 0, eleventhActorCalls = 0, eleventhRandomCalls = 0;
            for (int frontierIndex = 0; frontierIndex < eleventhFrontiers.Length; frontierIndex++)
            {
                JsonElement frontier = eleventhFrontiers[frontierIndex];
                var parent = successfulTenthBranches[frontierIndex];
                if (frontier.GetProperty("parentAction").GetUInt16() != parent.ParentAction ||
                    frontier.GetProperty("parentDirection").GetUInt16() != parent.Branch.GetProperty("action").GetUInt16())
                    throw new InvalidDataException("C2 independent level-five eleventh-action frontier order changed.");
                JsonElement source = frontier.GetProperty("source");
                byte[] sourceData = Convert.FromHexString(source.GetProperty("dataSegment").GetString()!);
                byte[] parentData = Convert.FromHexString(parent.Branch.GetProperty("dataSegment").GetString()!);
                Dictionary<ushort, byte[]> sourceRecords = ReadAllocations(source.GetProperty("allocations"));
                Dictionary<ushort, byte[]> parentRecords = ReadAllocations(parent.Branch.GetProperty("allocations"));
                if (!sourceData.AsSpan().SequenceEqual(parentData) || sourceRecords.Count != parentRecords.Count ||
                    sourceRecords.Any(pair => !parentRecords.TryGetValue(pair.Key, out byte[]? record) ||
                        !record.AsSpan().SequenceEqual(pair.Value)))
                    throw new InvalidDataException("C2 independent level-five eleventh-action source differs from its tenth-action result.");
                JsonElement[] branches = frontier.GetProperty("branches").EnumerateArray().ToArray();
                if (branches.Length != 8)
                    throw new InvalidDataException("C2 independent level-five eleventh-action frontier is incomplete.");
                for (int branchIndex = 0; branchIndex < branches.Length; branchIndex++)
                {
                    JsonElement branch = branches[branchIndex];
                    if (branch.GetProperty("action").GetUInt16() != branchIndex + 1 ||
                        branch.GetProperty("minimumStackPointer").GetInt32() < 0xce08)
                        throw new InvalidDataException("C2 independent level-five eleventh-action direction or stack evidence changed.");
                    bool moved = branch.GetProperty("nativeReturn").GetInt32() == 1;
                    eleventhOutcomes++;
                    if (moved) eleventhMoved++;
                    eleventhActorCalls += branch.GetProperty("trace").GetProperty("handlerCalls").GetArrayLength();
                    eleventhRandomCalls += branch.GetProperty("trace").GetProperty("randomCalls").GetArrayLength();
                    CompareMove(branch, sourceData, sourceRecords, expectedMoved: moved, compareGameplayHash: true);
                }
            }
            if (eleventhOutcomes != 144 || eleventhMoved != 105 || eleventhActorCalls != 1890 || eleventhRandomCalls != 525)
                throw new InvalidDataException("C2 independent level-five eleventh-action actor or RNG evidence changed.");
            Console.WriteLine("PASS C2 independent level-five seed eleventh movement: all 144 directions match across 18 successful tenth-action frontiers.");

            string twelfthPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
                "CastleOfTheWinds/evidence/ghidra/episode-2-generated-level-seed-twelfth-20261028-oracle.json.gz"));
            byte[] twelfthBytes = File.ReadAllBytes(twelfthPath);
            if (Convert.ToHexStringLower(SHA256.HashData(twelfthBytes)) !=
                "4a39053c652063a0387887df16fb2b600995b87d9c5d7deddb712ec4f384f9d6")
                throw new InvalidDataException("C2 independent level-five twelfth-action fixture bytes changed.");
            using var twelfthStream = new MemoryStream(twelfthBytes);
            using var twelfthGzip = new GZipStream(twelfthStream, CompressionMode.Decompress);
            using var twelfthOracle = JsonDocument.Parse(twelfthGzip);
            JsonElement twelfthFixture = twelfthOracle.RootElement;
            if (twelfthFixture.GetProperty("sourceSha256").GetString() != SourceHash ||
                twelfthFixture.GetProperty("parentFixtureSha256").GetString() !=
                    "2282ddbfa0ef39684697ce43806100b645f31b7d3d5f6126972598b1ea5472ad" ||
                twelfthFixture.GetProperty("parentResultSha256").GetString() !=
                    "40603cbfda0686f5285c41979e3440dbad19036cbebe6cdf6fc7c51a413027c6" ||
                twelfthFixture.GetProperty("resultSha256").GetString() !=
                    "41e5709668df16fece4743db5a810558fede112d768f574d441b6e92a4b20d62")
                throw new InvalidDataException("C2 independent level-five twelfth-action fixture provenance changed.");
            var successfulEleventhBranches = eleventhFrontiers.SelectMany(frontier =>
                frontier.GetProperty("branches").EnumerateArray()
                    .Where(branch => branch.GetProperty("nativeReturn").GetInt32() == 1)
                    .Select(branch => (ParentAction: frontier.GetProperty("parentAction").GetUInt16(),
                        ParentDirection: frontier.GetProperty("parentDirection").GetUInt16(), Branch: branch)))
                .ToArray();
            JsonElement[] twelfthFrontiers = twelfthFixture.GetProperty("frontiers").EnumerateArray().ToArray();
            if (twelfthFrontiers.Length != successfulEleventhBranches.Length)
                throw new InvalidDataException("C2 independent level-five twelfth-action frontier count changed.");
            int twelfthOutcomes = 0, twelfthMoved = 0, twelfthActorCalls = 0, twelfthRandomCalls = 0;
            for (int frontierIndex = 0; frontierIndex < twelfthFrontiers.Length; frontierIndex++)
            {
                JsonElement frontier = twelfthFrontiers[frontierIndex];
                var parent = successfulEleventhBranches[frontierIndex];
                if (frontier.GetProperty("parentAction").GetUInt16() != parent.ParentAction ||
                    frontier.GetProperty("parentDirection").GetUInt16() != parent.ParentDirection ||
                    frontier.GetProperty("parentContinuation").GetUInt16() != parent.Branch.GetProperty("action").GetUInt16())
                    throw new InvalidDataException("C2 independent level-five twelfth-action frontier order changed.");
                JsonElement source = frontier.GetProperty("source");
                byte[] sourceData = Convert.FromHexString(source.GetProperty("dataSegment").GetString()!);
                byte[] parentData = Convert.FromHexString(parent.Branch.GetProperty("dataSegment").GetString()!);
                Dictionary<ushort, byte[]> sourceRecords = ReadAllocations(source.GetProperty("allocations"));
                Dictionary<ushort, byte[]> parentRecords = ReadAllocations(parent.Branch.GetProperty("allocations"));
                if (!sourceData.AsSpan().SequenceEqual(parentData) || sourceRecords.Count != parentRecords.Count ||
                    sourceRecords.Any(pair => !parentRecords.TryGetValue(pair.Key, out byte[]? record) ||
                        !record.AsSpan().SequenceEqual(pair.Value)))
                    throw new InvalidDataException("C2 independent level-five twelfth-action source differs from its eleventh-action result.");
                JsonElement[] branches = frontier.GetProperty("branches").EnumerateArray().ToArray();
                if (branches.Length != 8)
                    throw new InvalidDataException("C2 independent level-five twelfth-action frontier is incomplete.");
                for (int branchIndex = 0; branchIndex < branches.Length; branchIndex++)
                {
                    JsonElement branch = branches[branchIndex];
                    if (branch.GetProperty("action").GetUInt16() != branchIndex + 1 ||
                        branch.GetProperty("minimumStackPointer").GetInt32() < 0xce08)
                        throw new InvalidDataException("C2 independent level-five twelfth-action direction or stack evidence changed.");
                    bool moved = branch.GetProperty("nativeReturn").GetInt32() == 1;
                    twelfthOutcomes++;
                    if (moved) twelfthMoved++;
                    twelfthActorCalls += branch.GetProperty("trace").GetProperty("handlerCalls").GetArrayLength();
                    twelfthRandomCalls += branch.GetProperty("trace").GetProperty("randomCalls").GetArrayLength();
                    CompareMove(branch, sourceData, sourceRecords, expectedMoved: moved, compareGameplayHash: true);
                }
            }
            if (twelfthOutcomes != 840 || twelfthMoved != 684 || twelfthActorCalls != 12312 || twelfthRandomCalls != 684)
                throw new InvalidDataException("C2 independent level-five twelfth-action actor or RNG evidence changed.");
            Console.WriteLine("PASS C2 independent level-five seed twelfth movement: all 840 directions match across 105 successful eleventh-action frontiers.");

            string thirteenthPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
                "CastleOfTheWinds/evidence/ghidra/episode-2-generated-level-seed-thirteenth-20261028-oracle.json.gz"));
            byte[] thirteenthBytes = File.ReadAllBytes(thirteenthPath);
            if (Convert.ToHexStringLower(SHA256.HashData(thirteenthBytes)) != "1cd6061f466cf0dc94ad6fb14dd6c95012b05fd20148fc84fd63db498b5998fe")
                throw new InvalidDataException("C2 independent level-five thirteenth-action fixture bytes changed.");
            using var thirteenthStream = new MemoryStream(thirteenthBytes);
            using var thirteenthGzip = new GZipStream(thirteenthStream, CompressionMode.Decompress);
            using var thirteenthOracle = JsonDocument.Parse(thirteenthGzip);
            JsonElement thirteenthFixture = thirteenthOracle.RootElement;
            if (thirteenthFixture.GetProperty("sourceSha256").GetString() != SourceHash ||
                thirteenthFixture.GetProperty("parentFixtureSha256").GetString() !=
                    "4a39053c652063a0387887df16fb2b600995b87d9c5d7deddb712ec4f384f9d6" ||
                thirteenthFixture.GetProperty("parentResultSha256").GetString() !=
                    "41e5709668df16fece4743db5a810558fede112d768f574d441b6e92a4b20d62" ||
                thirteenthFixture.GetProperty("resultSha256").GetString() != "99d7143d723c54c56bf53cacd10318f1f8a94a451c18cf9335626436e5769671")
                throw new InvalidDataException("C2 independent level-five thirteenth-action fixture provenance changed.");
            var successfulTwelfthBranches = twelfthFrontiers.SelectMany(frontier =>
                frontier.GetProperty("branches").EnumerateArray()
                    .Where(branch => branch.GetProperty("nativeReturn").GetInt32() == 1)
                    .Select(branch => (ParentAction: frontier.GetProperty("parentAction").GetUInt16(),
                        ParentDirection: frontier.GetProperty("parentDirection").GetUInt16(),
                        Branch: branch)))
                .ToArray();
            JsonElement[] thirteenthFrontiers = thirteenthFixture.GetProperty("frontiers").EnumerateArray().ToArray();
            if (thirteenthFrontiers.Length != successfulTwelfthBranches.Length)
                throw new InvalidDataException("C2 independent level-five thirteenth-action frontier count changed.");
            int thirteenthOutcomes = 0, thirteenthMoved = 0, thirteenthActorCalls = 0, thirteenthRandomCalls = 0;
            for (int frontierIndex = 0; frontierIndex < thirteenthFrontiers.Length; frontierIndex++)
            {
                JsonElement frontier = thirteenthFrontiers[frontierIndex];
                var parent = successfulTwelfthBranches[frontierIndex];
                if (frontier.GetProperty("parentAction").GetUInt16() != parent.ParentAction ||
                    frontier.GetProperty("parentDirection").GetUInt16() != parent.ParentDirection ||
                    frontier.GetProperty("parentContinuation").GetUInt16() != parent.Branch.GetProperty("action").GetUInt16())
                    throw new InvalidDataException("C2 independent level-five thirteenth-action frontier order changed.");
                JsonElement source = frontier.GetProperty("source");
                byte[] sourceData = Convert.FromHexString(source.GetProperty("dataSegment").GetString()!);
                byte[] parentData = Convert.FromHexString(parent.Branch.GetProperty("dataSegment").GetString()!);
                Dictionary<ushort, byte[]> sourceRecords = ReadAllocations(source.GetProperty("allocations"));
                Dictionary<ushort, byte[]> parentRecords = ReadAllocations(parent.Branch.GetProperty("allocations"));
                if (!sourceData.AsSpan().SequenceEqual(parentData) || sourceRecords.Count != parentRecords.Count ||
                    sourceRecords.Any(pair => !parentRecords.TryGetValue(pair.Key, out byte[]? record) ||
                        !record.AsSpan().SequenceEqual(pair.Value)) ||
                    source.GetProperty("globalAllocations").GetRawText() != parent.Branch.GetProperty("globalAllocations").GetRawText() ||
                    source.GetProperty("cursorPosition").GetRawText() != parent.Branch.GetProperty("cursorPosition").GetRawText() ||
                    source.GetProperty("nextHandle").GetUInt32() != parent.Branch.GetProperty("nextHandle").GetUInt32() ||
                    source.GetProperty("nextPointer").GetUInt32() != parent.Branch.GetProperty("nextPointer").GetUInt32() ||
                    source.GetProperty("nextGlobalHandle").GetUInt32() != parent.Branch.GetProperty("nextGlobalHandle").GetUInt32() ||
                    source.GetProperty("nextGlobalOffset").GetUInt32() != parent.Branch.GetProperty("nextGlobalOffset").GetUInt32() ||
                    source.GetProperty("nextGlobalSegment").GetUInt32() != parent.Branch.GetProperty("nextGlobalSegment").GetUInt32())
                    throw new InvalidDataException("C2 independent level-five thirteenth-action source differs from its twelfth-action result.");
                JsonElement[] branches = frontier.GetProperty("branches").EnumerateArray().ToArray();
                if (branches.Length != 8)
                    throw new InvalidDataException("C2 independent level-five thirteenth-action frontier is incomplete.");
                for (int branchIndex = 0; branchIndex < branches.Length; branchIndex++)
                {
                    JsonElement branch = branches[branchIndex];
                    if (branch.GetProperty("action").GetUInt16() != branchIndex + 1 ||
                        branch.GetProperty("minimumStackPointer").GetInt32() < 0xce08)
                        throw new InvalidDataException("C2 independent level-five thirteenth-action direction or stack evidence changed.");
                    bool moved = branch.GetProperty("nativeReturn").GetInt32() == 1;
                    thirteenthOutcomes++;
                    if (moved) thirteenthMoved++;
                    thirteenthActorCalls += branch.GetProperty("trace").GetProperty("handlerCalls").GetArrayLength();
                    thirteenthRandomCalls += branch.GetProperty("trace").GetProperty("randomCalls").GetArrayLength();
                    CompareMove(branch, sourceData, sourceRecords, expectedMoved: moved, compareGameplayHash: true);
                }
            }
            if (thirteenthOutcomes != 5472 || thirteenthMoved != 4550 ||
                thirteenthActorCalls != 81900 || thirteenthRandomCalls != 18200)
                throw new InvalidDataException("C2 independent level-five thirteenth-action actor or RNG evidence changed.");
            Console.WriteLine($"PASS C2 independent level-five seed thirteenth movement: all {thirteenthOutcomes} directions match across {thirteenthFrontiers.Length} successful twelfth-action frontiers.");
            string fourteenthPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
                "CastleOfTheWinds/evidence/ghidra/episode-2-generated-level-seed-fourteenth-20261028-oracle.json.gz"));
            byte[] fourteenthBytes = File.ReadAllBytes(fourteenthPath);
            if (Convert.ToHexStringLower(SHA256.HashData(fourteenthBytes)) != "1c549f4705ac7f177aad73c10fa5ecfd87899db62aaef46f25afe5d89a0004cc")
                throw new InvalidDataException("C2 independent level-five fourteenth-action fixture bytes changed.");
            using var fourteenthStream = new MemoryStream(fourteenthBytes);
            using var fourteenthGzip = new GZipStream(fourteenthStream, CompressionMode.Decompress);
            using var fourteenthOracle = JsonDocument.Parse(fourteenthGzip);
            JsonElement fourteenthFixture = fourteenthOracle.RootElement;
            if (fourteenthFixture.GetProperty("sourceSha256").GetString() != SourceHash ||
                fourteenthFixture.GetProperty("parentFixtureSha256").GetString() !=
                    "1cd6061f466cf0dc94ad6fb14dd6c95012b05fd20148fc84fd63db498b5998fe" ||
                fourteenthFixture.GetProperty("parentResultSha256").GetString() !=
                    "99d7143d723c54c56bf53cacd10318f1f8a94a451c18cf9335626436e5769671" ||
                fourteenthFixture.GetProperty("resultSha256").GetString() != "1604f2243e44869e79ee69071123e79cf5ee82aa01059c342e945b1140ba9f42")
                throw new InvalidDataException("C2 independent level-five fourteenth-action fixture provenance changed.");
            var successfulThirteenthBranches = thirteenthFrontiers.SelectMany(frontier =>
                frontier.GetProperty("branches").EnumerateArray()
                    .Where(branch => branch.GetProperty("nativeReturn").GetInt32() == 1)
                    .Select(branch => (ParentAction: frontier.GetProperty("parentAction").GetUInt16(),
                        ParentDirection: frontier.GetProperty("parentDirection").GetUInt16(),
                        Branch: branch)))
                .ToArray();
            JsonElement[] fourteenthFrontiers = fourteenthFixture.GetProperty("frontiers").EnumerateArray().ToArray();
            if (fourteenthFrontiers.Length != successfulThirteenthBranches.Length)
                throw new InvalidDataException("C2 independent level-five fourteenth-action frontier count changed.");
            int fourteenthOutcomes = 0, fourteenthMoved = 0, fourteenthActorCalls = 0, fourteenthRandomCalls = 0;
            for (int frontierIndex = 0; frontierIndex < fourteenthFrontiers.Length; frontierIndex++)
            {
                JsonElement frontier = fourteenthFrontiers[frontierIndex];
                var parent = successfulThirteenthBranches[frontierIndex];
                if (frontier.GetProperty("parentAction").GetUInt16() != parent.ParentAction ||
                    frontier.GetProperty("parentDirection").GetUInt16() != parent.ParentDirection ||
                    frontier.GetProperty("parentContinuation").GetUInt16() != parent.Branch.GetProperty("action").GetUInt16())
                    throw new InvalidDataException("C2 independent level-five fourteenth-action frontier order changed.");
                byte[] sourceData = Convert.FromHexString(parent.Branch.GetProperty("dataSegment").GetString()!);
                Dictionary<ushort, byte[]> sourceRecords = ReadAllocations(parent.Branch.GetProperty("allocations"));
                string sourceGlobalHash = GlobalAllocationHash(parent.Branch.GetProperty("globalAllocations"));
                JsonElement[] branches = frontier.GetProperty("branches").EnumerateArray().ToArray();
                if (branches.Length != 8)
                    throw new InvalidDataException("C2 independent level-five fourteenth-action frontier is incomplete.");
                for (int branchIndex = 0; branchIndex < branches.Length; branchIndex++)
                {
                    JsonElement branch = branches[branchIndex];
                    if (branch.GetProperty("action").GetUInt16() != branchIndex + 1 ||
                        branch.GetProperty("minimumStackPointer").GetInt32() < 0xce08)
                        throw new InvalidDataException("C2 independent level-five fourteenth-action direction or stack evidence changed.");
                    if (branch.GetProperty("globalAllocationsSha256").GetString() != sourceGlobalHash ||
                        branch.GetProperty("cursorPosition").GetRawText() != parent.Branch.GetProperty("cursorPosition").GetRawText() ||
                        branch.GetProperty("nextHandle").GetUInt32() != parent.Branch.GetProperty("nextHandle").GetUInt32() ||
                        branch.GetProperty("nextPointer").GetUInt32() != parent.Branch.GetProperty("nextPointer").GetUInt32() ||
                        branch.GetProperty("nextGlobalHandle").GetUInt32() != parent.Branch.GetProperty("nextGlobalHandle").GetUInt32() ||
                        branch.GetProperty("nextGlobalOffset").GetUInt32() != parent.Branch.GetProperty("nextGlobalOffset").GetUInt32() ||
                        branch.GetProperty("nextGlobalSegment").GetUInt32() != parent.Branch.GetProperty("nextGlobalSegment").GetUInt32())
                        throw new InvalidDataException("C2 independent level-five fourteenth-action changed global or allocator state.");
                    bool moved = branch.GetProperty("nativeReturn").GetInt32() == 1;
                    fourteenthOutcomes++;
                    if (moved) fourteenthMoved++;
                    fourteenthActorCalls += branch.GetProperty("trace").GetProperty("handlerCalls").GetArrayLength();
                    fourteenthRandomCalls += branch.GetProperty("trace").GetProperty("randomCalls").GetArrayLength();
                    CompareMove(branch, sourceData, sourceRecords, expectedMoved: moved, compareGameplayHash: true);
                }
            }
            if (fourteenthOutcomes != 36400 || fourteenthMoved != 31340 ||
                fourteenthActorCalls != 564120 || fourteenthRandomCalls != 31340)
                throw new InvalidDataException("C2 independent level-five fourteenth-action actor or RNG evidence changed.");
            Console.WriteLine($"PASS C2 independent level-five seed fourteenth movement: all {fourteenthOutcomes} directions match across {fourteenthFrontiers.Length} successful thirteenth-action frontiers.");
        }
        CheckLevelFiveSeedFrontier(games[1], "fifteenth", "aed28c0508ecc36b31d3227006359f4adc97d08c5f7f9981a76edcd9a8e456f7",
            "6bd7e5d93560dc31a414627d2f401a5adacbd22282c9170ae9a6af38362a778e",
            "1c549f4705ac7f177aad73c10fa5ecfd87899db62aaef46f25afe5d89a0004cc",
            "1604f2243e44869e79ee69071123e79cf5ee82aa01059c342e945b1140ba9f42", [3, 3]);
        CheckLevelFiveSeedFrontier(games[1], "sixteenth", "66a1911f3c1dd53a696578d31199b69b2cb9f6a849bf0425aac7610d03bf2fa4",
            "e949969c049a40df73aa47b8762689674ad652c38b8c9d80df68e1cdb13d04da",
            "aed28c0508ecc36b31d3227006359f4adc97d08c5f7f9981a76edcd9a8e456f7",
            "6bd7e5d93560dc31a414627d2f401a5adacbd22282c9170ae9a6af38362a778e", [3, 3, 3]);
        CheckLevelFiveSeedFrontier(games[1], "seventeenth", "ce77dcc587fcf0e1cbf05dcf71132af6029d7f5dab1019f8e01f864e9f073bee",
            "eb94446f0bf2189e022254035c092e3233e0fb408ec406a6c6977f0006b7c851",
            "66a1911f3c1dd53a696578d31199b69b2cb9f6a849bf0425aac7610d03bf2fa4",
            "e949969c049a40df73aa47b8762689674ad652c38b8c9d80df68e1cdb13d04da", [3, 3, 3, 5]);
        CheckLevelFiveSeedFrontier(games[1], "eighteenth", "a5ac05061656c58f19d0b660c74930efaad64aea39bbf5af68581837f40d209c",
            "4a7f94ff3d228bb55660297107ef3b2001a3d1e09c4af4ad69f55fa906ef8b19",
            "ce77dcc587fcf0e1cbf05dcf71132af6029d7f5dab1019f8e01f864e9f073bee",
            "eb94446f0bf2189e022254035c092e3233e0fb408ec406a6c6977f0006b7c851", [3, 3, 3, 5, 1]);
        CheckLevelFiveSeedFrontier(games[1], "nineteenth", "6516d5fae94fb8698ec31b497b4b765bde2eba30cf83dfb1075b379cbd07072e",
            "82507df2e0a4af9612f458b6433fa0d2b7850650673dd1364584ed168eaaa985",
            "a5ac05061656c58f19d0b660c74930efaad64aea39bbf5af68581837f40d209c",
            "4a7f94ff3d228bb55660297107ef3b2001a3d1e09c4af4ad69f55fa906ef8b19", [3, 3, 3, 5, 1, 5]);
        CheckLevelFiveSeedFrontier(games[1], "twentieth", "64062a5f0b443f9ff6b7e7a8c0d43e3e7d48e270ea6b3caae8ae3adbb14aeab0",
            "92f3abc4cc6b3d30e0cd63b6f7a2c09f0d58d193def0f3fd16c761a752f040c1",
            "6516d5fae94fb8698ec31b497b4b765bde2eba30cf83dfb1075b379cbd07072e",
            "82507df2e0a4af9612f458b6433fa0d2b7850650673dd1364584ed168eaaa985", [3, 3, 3, 5, 1, 5, 1]);
        CheckLevelFiveSeedFrontier(games[1], "twentyfirst", "1fbd5dcd0d563f821f6a990012936b75ac15e3fcc595fa32de5e10881f0e6aff",
            "361463b83ebce31ed702c16cf059ca427ef764e6a59831006579a155bfed80e3",
            "64062a5f0b443f9ff6b7e7a8c0d43e3e7d48e270ea6b3caae8ae3adbb14aeab0",
            "92f3abc4cc6b3d30e0cd63b6f7a2c09f0d58d193def0f3fd16c761a752f040c1", [3, 3, 3, 5, 1, 5, 1, 5]);
        CheckLevelFiveSeedFrontier(games[1], "twentysecond", "7478718e07b3c6acf518afe0532a37bb58895c76a763be967278ca8f3e90430e",
            "7c0cc86d6ded811b02fea2b577b9590dd9811cda141da416941bd9d6387a5ef1",
            "1fbd5dcd0d563f821f6a990012936b75ac15e3fcc595fa32de5e10881f0e6aff",
            "361463b83ebce31ed702c16cf059ca427ef764e6a59831006579a155bfed80e3", [3, 3, 3, 5, 1, 5, 1, 5, 1]);
        CheckLevelFiveSeedFrontier(games[1], "twentythird", "6ab39234fcb1993e3a3df07d689bc8b824e8a9b092056336e95a7d12bf6c0f8a",
            "a6479994f6dc0f281ae7bb81665f0f18e7d71f085cdff03cd9c8a42b11db6f47",
            "7478718e07b3c6acf518afe0532a37bb58895c76a763be967278ca8f3e90430e",
            "7c0cc86d6ded811b02fea2b577b9590dd9811cda141da416941bd9d6387a5ef1", [3, 3, 3, 5, 1, 5, 1, 5, 1, 5]);
        CheckLevelFiveSeedFrontier(games[1], "twentyfourth", "fc314251e25f0d43e9d0bb3529dabfcc3bf48c036c2e817bb48526e68825235d",
            "6998ba60e3bb97d6558252838c3c1a0df66ccf302fe24a0792f42e763edcbacc",
            "6ab39234fcb1993e3a3df07d689bc8b824e8a9b092056336e95a7d12bf6c0f8a",
            "a6479994f6dc0f281ae7bb81665f0f18e7d71f085cdff03cd9c8a42b11db6f47", [3, 3, 3, 5, 1, 5, 1, 5, 1, 5, 1]);
        CheckLevelFiveSeedFrontier(games[1], "twentyfifth", "1dc0541273f69226ce7bf02773dc2b57d0c0fe00b701b362147f005637eeb3ac",
            "aeec7c3ffdaa37e7a9a78d1a85b984dd6b61077d1c2aa14fffefa044e3903415",
            "fc314251e25f0d43e9d0bb3529dabfcc3bf48c036c2e817bb48526e68825235d",
            "6998ba60e3bb97d6558252838c3c1a0df66ccf302fe24a0792f42e763edcbacc", [3, 3, 3, 5, 1, 5, 1, 5, 1, 5, 1, 5]);
        CheckLevelFiveSeedFrontier(games[1], "twentysixth", "8a45d6c5b89102ecbd1755ef8adf1d8d1543f22462b741f1a8d4c0b1a276107f",
            "48483d57a07599a4efdfa488b6ae9bd54069bfd962ed3bf2e43d48488482048c",
            "1dc0541273f69226ce7bf02773dc2b57d0c0fe00b701b362147f005637eeb3ac",
            "aeec7c3ffdaa37e7a9a78d1a85b984dd6b61077d1c2aa14fffefa044e3903415", [3, 3, 3, 5, 1, 5, 1, 5, 1, 5, 1, 5]);
        CheckLevelFiveSeedFrontier(games[1], "twentyseventh", "07bb848089a3a5af599548683416d4eee25a868ddcbcf20fcda4e6e2a29c8d1f",
            "6ad74adfd93c1d052244b9e88a2d5d24449df1cf05354d51e60a8201fdbbe520",
            "8a45d6c5b89102ecbd1755ef8adf1d8d1543f22462b741f1a8d4c0b1a276107f",
            "48483d57a07599a4efdfa488b6ae9bd54069bfd962ed3bf2e43d48488482048c", [3, 3, 3, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1]);
        CheckLevelFiveSeedFrontier(games[1], "twentyeighth", "a8c8cff6ab84264b22f5b2ddef3734e62f095911ab7038dd5b8a5b32cfd901e9",
            "1c7aefbc281979d1f88f0c973dc6f3c43325f3438f434f094ce6f0d3fad15f72",
            "07bb848089a3a5af599548683416d4eee25a868ddcbcf20fcda4e6e2a29c8d1f",
            "6ad74adfd93c1d052244b9e88a2d5d24449df1cf05354d51e60a8201fdbbe520", [3, 3, 3, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5]);
        CheckLevelFiveSeedFrontier(games[1], "twentyninth", "1b9f9e1fbf344c6a85717d4aaced1baee04f611d6913d9f62d0a54a33585242f",
            "8194d3517a31b22cd5072ed3a8a64f6a1ba7080a6628e31ff1cf62109b9f3942",
            "a8c8cff6ab84264b22f5b2ddef3734e62f095911ab7038dd5b8a5b32cfd901e9",
            "1c7aefbc281979d1f88f0c973dc6f3c43325f3438f434f094ce6f0d3fad15f72", [3, 3, 3, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5]);
        CheckLevelFiveSeedFrontier(games[1], "thirtieth", "a4692d91ca4183d571cbcbf5610f2613ffa7d7a30ee206f952b9081678f1d4d3",
            "f3cdd53ed19a4947974fe296be96b15ef33a21b48e8279b7fcf81daff83c751c",
            "1b9f9e1fbf344c6a85717d4aaced1baee04f611d6913d9f62d0a54a33585242f",
            "8194d3517a31b22cd5072ed3a8a64f6a1ba7080a6628e31ff1cf62109b9f3942", [3, 3, 3, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1]);
        CheckLevelFiveSeedFrontier(games[1], "thirtyfirst", "fcf444faa25e4909caf39ca44d84a30e61a905a2355728097301ffe69e8dffe2",
            "d185a21a792bad5e692104ad54773bfab263797361ba1de130be04a4964dadf2",
            "a4692d91ca4183d571cbcbf5610f2613ffa7d7a30ee206f952b9081678f1d4d3",
            "f3cdd53ed19a4947974fe296be96b15ef33a21b48e8279b7fcf81daff83c751c", [3, 3, 3, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5]);
        CheckLevelFiveSeedFrontier(games[1], "thirtysecond", "0352b50f38bb7553eb034af6b6e042722ccf89e03f1358b5cf14486c0bab2b07",
            "0a75eabe829ad823d9eeb306b6ffba0b131e7f89746efc530316afeb67d1dba9",
            "fcf444faa25e4909caf39ca44d84a30e61a905a2355728097301ffe69e8dffe2",
            "d185a21a792bad5e692104ad54773bfab263797361ba1de130be04a4964dadf2", [3, 3, 3, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1]);
        CheckLevelFiveSeedFrontier(games[1], "thirtythird", "6182c49badf5e5a19519d393a4c0ac26352537b024d73b69c41fc8a5607c2d4c",
            "794133261fe3a61c900e7956b2252bdaaba55fe10b7d6294b5940b09099307df",
            "0352b50f38bb7553eb034af6b6e042722ccf89e03f1358b5cf14486c0bab2b07",
            "0a75eabe829ad823d9eeb306b6ffba0b131e7f89746efc530316afeb67d1dba9", [3, 3, 3, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5]);
        CheckLevelFiveSeedFrontier(games[1], "thirtyfourth", "46fcc2e8013a1b421bc2ccb5cc7155c465f45bc6c5dc504e433b78abf7742811",
            "98fca4d9da07c02afcfab62f6e8faf68a1f43039b1daa75ed6526ad3cf0eb8fe",
            "6182c49badf5e5a19519d393a4c0ac26352537b024d73b69c41fc8a5607c2d4c",
            "794133261fe3a61c900e7956b2252bdaaba55fe10b7d6294b5940b09099307df", [3, 3, 3, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1]);
        CheckLevelFiveSeedFrontier(games[1], "thirtyfifth", "ff0dd809d21ebff98eb37ba58f4bccff90883c6d79f3b4b1f95decd58a9ff645",
            "ca5ab722731da28654ae3619faac838caa68fefef4b389aea65e0b6519bdd3ff",
            "46fcc2e8013a1b421bc2ccb5cc7155c465f45bc6c5dc504e433b78abf7742811",
            "98fca4d9da07c02afcfab62f6e8faf68a1f43039b1daa75ed6526ad3cf0eb8fe", [3, 3, 3, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5]);
        CheckLevelFiveSeedFrontier(games[1], "thirtysixth", "ce9ab41312693c7b158d0a2dbddb4ba779444f87b62f836ae2667a3568b25f36",
            "4c3c93fc3ee60d817e7a373e5a807f33fbc5990e25172486eb2b29f3375e84a1",
            "ff0dd809d21ebff98eb37ba58f4bccff90883c6d79f3b4b1f95decd58a9ff645",
            "ca5ab722731da28654ae3619faac838caa68fefef4b389aea65e0b6519bdd3ff", [3, 3, 3, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1]);
        CheckLevelFiveSeedFrontier(games[1], "thirtyseventh", "f3bddccb3fc109c69ccbbfb3c838f13cefa994d80d947eff81fe63ecbe59b843",
            "293d303c316288eea7d2a1d41ab9a87618a1807a2d9b3f610551bf7d9d1b04a0",
            "ce9ab41312693c7b158d0a2dbddb4ba779444f87b62f836ae2667a3568b25f36",
            "4c3c93fc3ee60d817e7a373e5a807f33fbc5990e25172486eb2b29f3375e84a1", [3, 3, 3, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5]);
        CheckLevelFiveSeedFrontier(games[1], "thirtyeighth", "ca3fdeb09575a7eef084a3a4c16dc6600381b6372eed295e98561e645801e05e",
            "1f67f8515f5d291d9b5c0b06b4bb5e7ee243db2dfd76a633853c0a2118628a2a",
            "f3bddccb3fc109c69ccbbfb3c838f13cefa994d80d947eff81fe63ecbe59b843",
            "293d303c316288eea7d2a1d41ab9a87618a1807a2d9b3f610551bf7d9d1b04a0", [3, 3, 3, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1]);
        CheckLevelFiveSeedFrontier(games[1], "thirtyninth", "6101e1773437936d1aac04a8d7313787064588f9931430d866ee190af91d629d",
            "7385bd821187dc2c63e03e7a4ccbeb3da66a50612d82442ddf7a102086b1edf0",
            "ca3fdeb09575a7eef084a3a4c16dc6600381b6372eed295e98561e645801e05e",
            "1f67f8515f5d291d9b5c0b06b4bb5e7ee243db2dfd76a633853c0a2118628a2a", [3, 3, 3, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5]);
        CheckLevelFiveSeedFrontier(games[1], "fortieth", "4ae3eec6813e76178f67d1d3ee47387a8a22267665b43df8927c6ed6e5a77533",
            "494b935551cc8eed655fb0117d4c10306aed1003a80e3b9994995349cfa7ea18",
            "6101e1773437936d1aac04a8d7313787064588f9931430d866ee190af91d629d",
            "7385bd821187dc2c63e03e7a4ccbeb3da66a50612d82442ddf7a102086b1edf0", [3, 3, 3, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1]);
        CheckLevelFiveSeedFrontier(games[1], "fortyfirst", "ec23bcda46c8ddbaa8bf4f67aa2add02b00c4e1ca75286b6e7196e4b8a2fb3ae",
            "e594fc91fc02389f6c2870cfc4d759fcbed014192eaa90c0dfc7054c070511d8",
            "4ae3eec6813e76178f67d1d3ee47387a8a22267665b43df8927c6ed6e5a77533",
            "494b935551cc8eed655fb0117d4c10306aed1003a80e3b9994995349cfa7ea18", [3, 3, 3, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5]);
        CheckLevelFiveSeedFrontier(games[1], "fortysecond", "c5ea8e36faefe8df220e600f4a73a6a1277a8fc7a0a099037478e2f68d4bf686",
            "a4778832adb79cbd6319d1b557dfcba5ff5bf1cfead7bc97ed75978e7abd6ec0",
            "ec23bcda46c8ddbaa8bf4f67aa2add02b00c4e1ca75286b6e7196e4b8a2fb3ae",
            "e594fc91fc02389f6c2870cfc4d759fcbed014192eaa90c0dfc7054c070511d8", [3, 3, 3, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1]);
        CheckLevelFiveSeedFrontier(games[1], "fortythird", "b4ae2c42d1e56f71410a96be48eed752ddabef181c9f3bdc005dc755c3acdb69",
            "186ba60cba4a583a253c6c3ce5f225d35c91342eeb4f3e207f7991431eaa3a8f",
            "c5ea8e36faefe8df220e600f4a73a6a1277a8fc7a0a099037478e2f68d4bf686",
            "a4778832adb79cbd6319d1b557dfcba5ff5bf1cfead7bc97ed75978e7abd6ec0", [3, 3, 3, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5]);
        CheckLevelFiveSeedFrontier(games[1], "fortyfourth", "163529687579bb7d180803654d1e9c37d666f3124e03588423dffdd196b4e867",
            "61a28d67bc1a089d8d9cfb2f702041f5dd22e977dbe24d675d568453267965bd",
            "b4ae2c42d1e56f71410a96be48eed752ddabef181c9f3bdc005dc755c3acdb69",
            "186ba60cba4a583a253c6c3ce5f225d35c91342eeb4f3e207f7991431eaa3a8f", [3, 3, 3, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 5]);
        CheckLevelFiveSeedFrontier(games[1], "fortyfifth", "5068fe4395c39d6efb54a73f1ce709240965dca2b5e582ee4919f9b7a7bc8fa3",
            "74a00bdf4b6de38bef1ec5eedaf69b5e931a82bf04a581b673b598736df2c971",
            "163529687579bb7d180803654d1e9c37d666f3124e03588423dffdd196b4e867",
            "61a28d67bc1a089d8d9cfb2f702041f5dd22e977dbe24d675d568453267965bd", [3, 3, 3, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 5, 5]);
        CheckLevelFiveSeedFrontier(games[1], "fortysixth", "b3b126157cd9f75dc5b81e15cc601fac49d19fc8c76e444b138c6616a9c86c20",
            "fce696f47f49f734316287f61a224ad0b981ffc346f8fc3bd9b4355cfcc691fa",
            "5068fe4395c39d6efb54a73f1ce709240965dca2b5e582ee4919f9b7a7bc8fa3",
            "74a00bdf4b6de38bef1ec5eedaf69b5e931a82bf04a581b673b598736df2c971", [3, 3, 3, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 5, 5, 5]);
        CheckLevelFiveSeedFrontier(games[1], "fortyseventh", "22fd848ae444658cd8e972ef05d1e72d7b3b2a592e48cc3cfd0fc35c2a5eb93d",
            "6bf3c33bb3ba4c2d3e0b7251417b36e7999ee28fbec8678cbcb5816a37e2a8a6",
            "b3b126157cd9f75dc5b81e15cc601fac49d19fc8c76e444b138c6616a9c86c20",
            "fce696f47f49f734316287f61a224ad0b981ffc346f8fc3bd9b4355cfcc691fa", [3, 3, 3, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 5, 5, 5, 5]);
        CheckLevelFiveSeedFrontier(games[1], "fortyeighth", "88066121e2fb20dcc7b6b4698ea16a17e4d0b6217bf679df0b548510a9229585",
            "fe3fb3ccbd05e7937800ed1dc43454d98859f83f8e9c7e578433c31964091879",
            "22fd848ae444658cd8e972ef05d1e72d7b3b2a592e48cc3cfd0fc35c2a5eb93d",
            "6bf3c33bb3ba4c2d3e0b7251417b36e7999ee28fbec8678cbcb5816a37e2a8a6", [3, 3, 3, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 5, 5, 5, 5, 5]);
        CheckLevelFiveSeedFrontier(games[1], "fortyninth", "7e651e0a9b9064effbd1b8e57a967273c26eec250343093a7d08aa8660b11b2c",
            "94ab7b0981d4ab9e80676744efc42b352bc861108ccbc10872ccfeb03f1c7ecf",
            "88066121e2fb20dcc7b6b4698ea16a17e4d0b6217bf679df0b548510a9229585",
            "fe3fb3ccbd05e7937800ed1dc43454d98859f83f8e9c7e578433c31964091879", [3, 3, 3, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 5, 5, 5, 5, 5, 5]);
        CheckLevelFiveSeedFrontier(games[1], "fiftieth", "af15427fc6b81b1ba717a459e5bc264e103b00a8086a4cf7e7e6bf804707f71c",
            "3bba252337706de90cb288b6de19039537c1ac4923f25cf0b2ef178f4beb6b2f",
            "7e651e0a9b9064effbd1b8e57a967273c26eec250343093a7d08aa8660b11b2c",
            "94ab7b0981d4ab9e80676744efc42b352bc861108ccbc10872ccfeb03f1c7ecf", [3, 3, 3, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 5, 5, 5, 5, 5, 5, 5]);
        CheckLevelFiveSeedFrontier(games[1], "fiftyfirst", "172537f46d3eb109ea3e2818a96418067367546a7f5ae729be0e00b279cd222a",
            "31fbb47271ebcca88f7d329150dccda6cab4819a2184387d0f4103fb664f4106",
            "af15427fc6b81b1ba717a459e5bc264e103b00a8086a4cf7e7e6bf804707f71c",
            "3bba252337706de90cb288b6de19039537c1ac4923f25cf0b2ef178f4beb6b2f", [3, 3, 3, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 5, 5, 5, 5, 5, 5, 5, 5]);
        CheckLevelFiveSeedFrontier(games[1], "fiftysecond", "ddf474678007938faf07c47a5d2b6edb20f21ec1c7f55d30c13fd3300d9258a0",
            "85dcbc0e6050892d283c5a2f0cd490271b1bb16248a8e8f399911732a322749e",
            "172537f46d3eb109ea3e2818a96418067367546a7f5ae729be0e00b279cd222a",
            "31fbb47271ebcca88f7d329150dccda6cab4819a2184387d0f4103fb664f4106", [3, 3, 3, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 5, 5, 5, 5, 5, 5, 5, 5, 1]);
        CheckLevelFiveSeedFrontier(games[1], "fiftythird", "1a0a0419b9f1420059e60394b20861a8e46a960c1d9d041d0c50710acc8d2de1",
            "7b7c91b4954f13b4537396ba833e5412a75027066f348ff99d6ee6caeb5b091d",
            "ddf474678007938faf07c47a5d2b6edb20f21ec1c7f55d30c13fd3300d9258a0",
            "85dcbc0e6050892d283c5a2f0cd490271b1bb16248a8e8f399911732a322749e", [3, 3, 3, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 5, 5, 5, 5, 5, 5, 5, 5, 1, 5]);
        CheckLevelFiveSeedFrontier(games[1], "fiftyfourth", "8545b05ade9373b0a0888caeed721a13fdba40b5c9c0391af444a4520524e728",
            "bdbdd4374635532ea80146dd37890927085049c86c33cffd9e087b9d1622d6cb",
            "1a0a0419b9f1420059e60394b20861a8e46a960c1d9d041d0c50710acc8d2de1",
            "7b7c91b4954f13b4537396ba833e5412a75027066f348ff99d6ee6caeb5b091d", [3, 3, 3, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 5, 5, 5, 5, 5, 5, 5, 5, 1, 5, 1]);
        CheckLevelFiveSeedFrontier(games[1], "fiftyfifth", "874d6a67592f8d037e31656413987e792502b47d3e68028e82f03b7c689fa3f9",
            "4098ed2e17810793e2b524a23126b66c08b4194b6674d454afcf6d1f40767f19",
            "8545b05ade9373b0a0888caeed721a13fdba40b5c9c0391af444a4520524e728",
            "bdbdd4374635532ea80146dd37890927085049c86c33cffd9e087b9d1622d6cb", [3, 3, 3, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 5, 5, 5, 5, 5, 5, 5, 5, 1, 5, 1, 7]);
        CheckLevelFiveSeedFrontier(games[1], "fiftysixth", "48e73eea83e6a3e4fd376f48a728a2a1f029f665087e667f779bf1181c4f6935",
            "5320a86b96d55379a398350085af3242d614f063c30be8f23a1afa8e83d2d76a",
            "874d6a67592f8d037e31656413987e792502b47d3e68028e82f03b7c689fa3f9",
            "4098ed2e17810793e2b524a23126b66c08b4194b6674d454afcf6d1f40767f19", [3, 3, 3, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 5, 5, 5, 5, 5, 5, 5, 5, 1, 5, 1, 7, 1]);
        CheckLevelFiveSeedFrontier(games[1], "fiftyseventh", "ad75b0092915fc46364fd588f7c5c86f50c90fe9ca93b7ad7f4a707939947ae5",
            "16601d4f693ec3f7229158e82a2837c6c4bae29e1dbaaf0877b7bfb7d3a070bc",
            "48e73eea83e6a3e4fd376f48a728a2a1f029f665087e667f779bf1181c4f6935",
            "5320a86b96d55379a398350085af3242d614f063c30be8f23a1afa8e83d2d76a",
            [3, 3, 3, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 5, 5, 5, 5, 5, 5, 5, 5, 1, 5, 1, 7, 1, 1]);
        CheckLevelFiveSeedFrontier(games[1], "fiftyeighth", "b65f1c97b4bdae3e30e14c06b88993707488d92031e4e36406503d7d482f2ad5",
            "5f67bb3ab9ef741f11f6ca2ff53687f4e776b992bf052fb5aebd9915dc3b518d",
            "ad75b0092915fc46364fd588f7c5c86f50c90fe9ca93b7ad7f4a707939947ae5",
            "16601d4f693ec3f7229158e82a2837c6c4bae29e1dbaaf0877b7bfb7d3a070bc",
            [3, 3, 3, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 5, 5, 5, 5, 5, 5, 5, 5, 1, 5, 1, 7, 1, 1, 1]);
        CheckLevelFiveSeedFrontier(games[1], "fiftyninth", "4091446c1784cd36358f36be0f0776944917345f185cb5b475babda908cd263b",
            "79e186e0160f0158224fe62b9ae8282edd05eb15b91fa1fb940ed9e20ee2d41e",
            "b65f1c97b4bdae3e30e14c06b88993707488d92031e4e36406503d7d482f2ad5",
            "5f67bb3ab9ef741f11f6ca2ff53687f4e776b992bf052fb5aebd9915dc3b518d",
            [3, 3, 3, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 5, 5, 5, 5, 5, 5, 5, 5, 1, 5, 1, 7, 1, 1, 1, 1]);
        CheckLevelFiveSeedFrontier(games[1], "sixtieth", "ff379f6b01fb344245c1289e47cba0b36254219e920295e78e6bb5d2f49b9d94",
            "3363962fc7f2d0bfa04ffdd84c1fff24c33f914dce3e0042ab1519008bf0f147",
            "4091446c1784cd36358f36be0f0776944917345f185cb5b475babda908cd263b",
            "79e186e0160f0158224fe62b9ae8282edd05eb15b91fa1fb940ed9e20ee2d41e",
            [3, 3, 3, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 5, 5, 5, 5, 5, 5, 5, 5, 1, 5, 1, 7, 1, 1, 1, 1, 1]);
        CheckLevelFiveSeedFrontier(games[1], "sixtyfirst", "97b07f0415ec5f0fba6d136d9fc42c4734c7a331192fd16e6d666a2dfd4d1253",
            "52c43499108841760e87d0049545a72d9717cbcc281182f9958181e0b2ce7c48",
            "ff379f6b01fb344245c1289e47cba0b36254219e920295e78e6bb5d2f49b9d94",
            "3363962fc7f2d0bfa04ffdd84c1fff24c33f914dce3e0042ab1519008bf0f147",
            [3, 3, 3, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 5, 5, 5, 5, 5, 5, 5, 5, 1, 5, 1, 7, 1, 1, 1, 1, 1, 2]);
        CheckLevelFiveSeedFrontier(games[1], "sixtysecond", "b5d42a1d0055ed8e497a225a2f6c8a76edd622c71318e0d220a8c1f6faad59bc",
            "bb95616c8367e2f91953363fed8f7e4a83ac8c3ca1a733e819e07c39284fa721",
            "97b07f0415ec5f0fba6d136d9fc42c4734c7a331192fd16e6d666a2dfd4d1253",
            "52c43499108841760e87d0049545a72d9717cbcc281182f9958181e0b2ce7c48",
            [3, 3, 3, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 5, 5, 5, 5, 5, 5, 5, 5, 1, 5, 1, 7, 1, 1, 1, 1, 1, 2, 1]);
        CheckLevelFiveSeedFrontier(games[1], "sixtythird", "4626fd7a3496be2e98d641515357f85a6dcb91b68a0eee589432bf5679aa9945",
            "b5559a72ee7fa24688b56578113bdf5fd3e68a912f43628e984d7c74be188d17",
            "b5d42a1d0055ed8e497a225a2f6c8a76edd622c71318e0d220a8c1f6faad59bc",
            "bb95616c8367e2f91953363fed8f7e4a83ac8c3ca1a733e819e07c39284fa721",
            [3, 3, 3, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 5, 5, 5, 5, 5, 5, 5, 5, 1, 5, 1, 7, 1, 1, 1, 1, 1, 2, 1, 1]);
        CheckLevelFiveSeedFrontier(games[1], "sixtyfourth", "7e2edc5d9edc3cc5ae5b10b748e12c1c74e94dd14bf4d59b7b7fe2191957131b",
            "43a9b7563a02a6a47107eb49d531c5806c981b711c7b465b4d48bcce80df8986",
            "4626fd7a3496be2e98d641515357f85a6dcb91b68a0eee589432bf5679aa9945",
            "b5559a72ee7fa24688b56578113bdf5fd3e68a912f43628e984d7c74be188d17",
            [3, 3, 3, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 5, 5, 5, 5, 5, 5, 5, 5, 1, 5, 1, 7, 1, 1, 1, 1, 1, 2, 1, 1, 7]);
        CheckLevelFiveSeedFrontier(games[1], "sixtyfifth", "8f602e3ad2af8d5e0b3239d76308d75d93d1bbeac45efebc0b35a5bf0769596c",
            "aa36eaf4acc658076c29a845323fb01301e554c2cd68a9d6d62fd6fa033207bc",
            "7e2edc5d9edc3cc5ae5b10b748e12c1c74e94dd14bf4d59b7b7fe2191957131b",
            "43a9b7563a02a6a47107eb49d531c5806c981b711c7b465b4d48bcce80df8986",
            [3, 3, 3, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 5, 5, 5, 5, 5, 5, 5, 5, 1, 5, 1, 7, 1, 1, 1, 1, 1, 2, 1, 1, 7, 7]);
        CheckLevelFiveSeedFrontier(games[1], "sixtysixth", "bbb12ded2558be4419bfacc8e275df5fdf53ec07058d1bb375bc4e9ff270be97",
            "d4e8a737b0da1fa1919b3725495c3c5a1abadd53cfb954cfb2efc2535e958a31",
            "8f602e3ad2af8d5e0b3239d76308d75d93d1bbeac45efebc0b35a5bf0769596c",
            "aa36eaf4acc658076c29a845323fb01301e554c2cd68a9d6d62fd6fa033207bc",
            [3, 3, 3, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 5, 5, 5, 5, 5, 5, 5, 5, 1, 5, 1, 7, 1, 1, 1, 1, 1, 2, 1, 1, 7, 7, 7]);
        CheckLevelFiveSeedFrontier(games[1], "sixtyseventh", "ebda46c94b258fec98e2b94489c736c71932f9c988e06e171eb27d3e2c49739a",
            "5478414638434483d4eb96d8abd53261d5513e3361b7afb66248fcf3fc5fa1b3",
            "bbb12ded2558be4419bfacc8e275df5fdf53ec07058d1bb375bc4e9ff270be97",
            "d4e8a737b0da1fa1919b3725495c3c5a1abadd53cfb954cfb2efc2535e958a31", [3, 3, 3, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 5, 5, 5, 5, 5, 5, 5, 5, 1, 5, 1, 7, 1, 1, 1, 1, 1, 2, 1, 1, 7, 7, 7]);
        CheckLevelFiveSeedFrontier(games[1], "sixtyeighth", "8ec579d080ec9dbb8fa5829257d36e97d978ff8dd42efc81246bee16cce9370c",
            "7f4fbfe357fcee1fc3bea159ed458d8ba103b2ac4a347c13ce78caf4a1d8e248",
            "ebda46c94b258fec98e2b94489c736c71932f9c988e06e171eb27d3e2c49739a",
            "5478414638434483d4eb96d8abd53261d5513e3361b7afb66248fcf3fc5fa1b3", [3, 3, 3, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 5, 5, 5, 5, 5, 5, 5, 5, 1, 5, 1, 7, 1, 1, 1, 1, 1, 2, 1, 1, 7, 7, 7, 3]);
        CheckLevelFiveSeedFrontier(games[1], "sixtyninth", "01bbfc9d6eb636a629a2420de5c85a155ab72864946bf8794e5c6b1b2261212a",
            "7633623a66ca1ffed75d8ce10db965a44323b4d3c5636fa8b79e2f3c273869ae",
            "8ec579d080ec9dbb8fa5829257d36e97d978ff8dd42efc81246bee16cce9370c",
            "7f4fbfe357fcee1fc3bea159ed458d8ba103b2ac4a347c13ce78caf4a1d8e248", [3, 3, 3, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 5, 5, 5, 5, 5, 5, 5, 5, 1, 5, 1, 7, 1, 1, 1, 1, 1, 2, 1, 1, 7, 7, 7, 3, 3]);
        CheckLevelFiveSeedFrontier(games[1], "seventieth", "1f54956434c46ab07add35d9de16d6f82d92fc8f2e04a8d2ab242efea9fa6a57",
            "9dcd15f47e2b230f1c13d7f7cb37a5371be16720e38b76cd4bb6ee704879cb97",
            "01bbfc9d6eb636a629a2420de5c85a155ab72864946bf8794e5c6b1b2261212a",
            "7633623a66ca1ffed75d8ce10db965a44323b4d3c5636fa8b79e2f3c273869ae", [3, 3, 3, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 1, 5, 5, 5, 5, 5, 5, 5, 5, 5, 1, 5, 1, 7, 1, 1, 1, 1, 1, 2, 1, 1, 7, 7, 7, 3, 3, 4]);

        var routePlayer = new RecoveredEpisodeTwoNewPlayer(initialData.ToArray(), ItemStore.Word(initialData, 0x4ef0),
            initialRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()));
        var routeObjects = new Dictionary<byte, byte[]>();
        var routeHandles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(initialData, 0x4a66 + index * 2);
            if (handle != 0 && initialRecords.TryGetValue(handle, out byte[]? record))
            {
                routeObjects.Add((byte)index, record.ToArray());
                routeHandles.Add((byte)index, handle);
            }
        }
        var routeWorld = new RecoveredEpisodeTwoStartWorld(routePlayer, (short)ItemStore.Word(initialData, 0x0388),
            (short)ItemStore.Word(initialData, 0x038a), new(initialData[0x4e23], initialData[0x4e22]),
            routeObjects, routeHandles);
        var routeSession = new EpisodeTwoStartSession(games[1], routeWorld, importedPartOne: false, showPartOneStory: false);
        JsonElement[] route = root.GetProperty("dueSequence").EnumerateArray().ToArray();
        if (route.Length != 8) throw new InvalidDataException("C2 level-five sequential route capture is incomplete.");
        for (int index = 0; index < route.Length; index++)
        {
            JsonElement step = route[index];
            EpisodeTwoMoveResult result;
            try { result = routeSession.Move(step.GetProperty("action").GetUInt16()); }
            catch (NotSupportedException exception)
            {
                throw new InvalidDataException($"C2 level-five sequential route step {index + 1} reached an unrecovered actor turn.", exception);
            }
            byte[] nativeData = Convert.FromHexString(step.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> nativeRecords = ReadAllocations(step.GetProperty("allocations"));
            byte[] managedData = routeSession.World.Player.Data;
            int dataDifference = FirstDifference(managedData, nativeData, 0xd000);
            ushort? recordDifference = null;
            int recordOffset = -1;
            foreach (var pair in nativeRecords)
            {
                if (!routeSession.World.Player.Items.TryGetValue(pair.Key, out byte[]? current))
                {
                    recordDifference = pair.Key;
                    recordOffset = -1;
                    break;
                }
                int difference = FirstDifference(current, pair.Value, pair.Value.Length);
                if (difference < 0) continue;
                recordDifference = pair.Key;
                recordOffset = difference;
                break;
            }
            if (!result.Moved || step.GetProperty("nativeReturn").GetInt32() != 1 || dataDifference >= 0 ||
                routeSession.World.Player.Items.Count != nativeRecords.Count || recordDifference.HasValue)
            {
                string dataValue = dataDifference < 0 ? "match" : $"{managedData[dataDifference]:x2}/{nativeData[dataDifference]:x2}";
                string recordValue = recordDifference is not { } handle || recordOffset < 0 ? "unavailable" :
                    $"{routeSession.World.Player.Items[handle][recordOffset]:x2}/{nativeRecords[handle][recordOffset]:x2}";
                throw new InvalidDataException($"C2 level-five sequential route step {index + 1} differs from native: data offset {dataDifference} values {dataValue}, heap handle {recordDifference?.ToString("x4") ?? "none"} offset {recordOffset} values {recordValue}.");
            }
            CompareGeneratedScene(routeSession.Scene(), FindGeneratedSceneFrame(sceneOracle.RootElement, routeSession.World), routeSession.World);
        }
        JsonElement additionalStates = root.GetProperty("additionalLevelStates");
        JsonElement[] additionalTraces = root.GetProperty("additionalLevelTraces").EnumerateArray().ToArray();
        (int Level, ushort Action)[] expectedAdditional = [(3, 3), (3, 7), (4, 1), (4, 2), (4, 6), (4, 7), (4, 1)];
        if (additionalTraces.Length != expectedAdditional.Length || additionalStates.EnumerateObject().Count() != 2)
            throw new InvalidDataException("C2 generated-level movement fixture lacks its level-three and level-four captures.");
        for (int index = 0; index < additionalTraces.Length; index++)
        {
            JsonElement trace = additionalTraces[index];
            int level = trace.GetProperty("level").GetInt32();
            if ((level, trace.GetProperty("action").GetUInt16()) != expectedAdditional[index])
                throw new InvalidDataException("C2 generated-level movement fixture changed its supported level-three/four actions.");
            JsonElement state = additionalStates.GetProperty(level.ToString());
            bool wakeRollZero = trace.TryGetProperty("case", out JsonElement traceCase) && traceCase.GetString() == "wake-roll-zero";
            byte[] floorData = Convert.FromHexString(state.GetProperty("dataSegment").GetString()!);
            byte[] sourceData = wakeRollZero
                ? Convert.FromHexString(trace.GetProperty("sourceDataSegment").GetString()!)
                : floorData;
            if (ItemStore.Word(floorData, 0x0096) != level ||
                ItemStore.Word(floorData, 0x0388) != (level == 3 ? 48 : 56) ||
                wakeRollZero && ItemStore.Read32(sourceData, 0x4FCA) != 1)
                throw new InvalidDataException("C2 generated-level movement fixture has an invalid source-floor state.");
            Dictionary<ushort, byte[]> records = ReadAllocations(wakeRollZero
                ? trace.GetProperty("sourceAllocations") : state.GetProperty("allocations"));
            ushort action = trace.GetProperty("action").GetUInt16();
            JsonElement[] randomCalls = trace.GetProperty("randomCalls").EnumerateArray().ToArray();
            int expectedCalls = level == 4 && action != 2 ? 1 : 0;
            if (randomCalls.Length != expectedCalls)
                throw new InvalidDataException($"C2 level-{level} action {action} has an unexpected native RNG-call count.");
            if (expectedCalls != 0)
            {
                JsonElement randomCall = randomCalls[0];
                byte[] nativeData = Convert.FromHexString(trace.GetProperty("dataSegment").GetString()!);
                RandomStep expected = EpisodeTwoRandomRules.Next(ItemStore.Read32(sourceData, 0x4FCA), 2);
                Dictionary<ushort, byte[]> nativeRecords = ReadAllocations(trace.GetProperty("allocations"));
                byte[] nativeSpecies97 = nativeRecords.Values.Single(actor => actor.Length >= 38 && actor[1] == 97);
                bool expectedActive = expected.Value != 0;
                if (randomCall.GetProperty("species").GetInt32() != 97 || randomCall.GetProperty("bound").GetUInt16() != 2 ||
                    randomCall.GetProperty("state").GetUInt32() != ItemStore.Read32(sourceData, 0x4FCA) ||
                    ItemStore.Read32(nativeData, 0x4FCA) != expected.State ||
                    ((nativeSpecies97[10] & 1) != 0) != expectedActive ||
                    BinaryPrimitives.ReadUInt32LittleEndian(nativeSpecies97.AsSpan(14)) != ItemStore.Word(nativeData, 0x3D0A))
                    throw new InvalidDataException("C2 species97 wake RNG result, active flag or no-due clock differs from native.");
            }
            CompareMove(trace, sourceData, records, compareGeneratedScene: true);
        }
        string floorObjectPath = Path.Combine(Path.GetDirectoryName(path)!, "episode-2-floor-object-movement-oracle.json.gz");
        string floorObjectHash = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(floorObjectPath)));
        if (floorObjectHash != "2b9c89952cc7def5f61b30cd57f0224265e191d814ac15c37ef6bdb1eb0ec1a4")
            throw new InvalidDataException($"C2 floor-object movement fixture bytes changed: {floorObjectHash} at {floorObjectPath}.");
        using var floorObjectFile = File.OpenRead(floorObjectPath);
        using var floorObjectGzip = new GZipStream(floorObjectFile, CompressionMode.Decompress);
        using JsonDocument floorObjectDocument = JsonDocument.Parse(floorObjectGzip);
        JsonElement floorObjectRoot = floorObjectDocument.RootElement;
        if (floorObjectRoot.GetProperty("sourceSha256").GetString() != SourceHash ||
            floorObjectRoot.GetProperty("baseFixtureSha256").GetString() != FixtureHash ||
            floorObjectRoot.GetProperty("resultSha256").GetString() != "b7d2cc6009b36355419b4dd7ad386348caebfc43c3ba41bb620f6d3c7c4ecbcc")
            throw new InvalidDataException("C2 floor-object movement fixture lineage changed.");
        JsonElement floorMovementSlice = floorObjectRoot.GetProperty("instructionSlice");
        byte[] floorMovementCode = games[1].Data(games[1].Segments[floorMovementSlice.GetProperty("segmentIndex").GetInt32()]);
        if (Convert.ToHexStringLower(SHA256.HashData(floorMovementCode.AsSpan(
                floorMovementSlice.GetProperty("offset").GetInt32(), floorMovementSlice.GetProperty("length").GetInt32()))) !=
            floorMovementSlice.GetProperty("sha256").GetString())
            throw new InvalidDataException("C2 floor movement original instruction slice changed.");
        JsonElement floorObjectTrace = floorObjectRoot.GetProperty("trace");
        byte[] floorObjectSource = Convert.FromHexString(floorObjectTrace.GetProperty("sourceDataSegment").GetString()!);
        Dictionary<ushort, byte[]> floorObjectRecords = ReadAllocations(floorObjectTrace.GetProperty("sourceAllocations"));
        byte floorObjectIndex = floorObjectTrace.GetProperty("objectIndex").GetByte();
        int floorTargetX = floorObjectTrace.GetProperty("destination")[0].GetInt32();
        int floorTargetY = floorObjectTrace.GetProperty("destination")[1].GetInt32();
        int floorTargetCell = 0x0cf2 + (floorTargetY * 64 + floorTargetX) * 3;
        ushort floorObjectHandle = ItemStore.Word(floorObjectSource, 0x4a66 + floorObjectIndex * 2);
        byte[] floorObjectRecord = floorObjectRecords[floorObjectHandle];
        if (ItemStore.Word(floorObjectSource, 0x0096) != 3 || floorObjectTrace.GetProperty("action").GetUInt16() != 3 ||
            floorObjectTrace.GetProperty("nativeReturn").GetInt32() != 1 || floorObjectSource[0x4e23] != 29 ||
            floorObjectSource[0x4e22] != 32 || floorTargetX != 30 || floorTargetY != 32 ||
            floorObjectSource[floorTargetCell] != 1 || floorObjectSource[floorTargetCell + 1] != 2 ||
            floorObjectSource[floorTargetCell + 2] != floorObjectIndex || ItemStore.Word(floorObjectRecord, 0) != 0 ||
            ItemStore.Word(floorObjectRecord, 2) == 0 || !floorObjectRecords.ContainsKey(ItemStore.Word(floorObjectRecord, 2)) ||
            floorObjectTrace.GetProperty("randomCalls").GetArrayLength() != 0)
            throw new InvalidDataException("C2 floor-object movement trace has an invalid source object or native path.");
        byte[] floorObjectAfter = Convert.FromHexString(floorObjectTrace.GetProperty("dataSegment").GetString()!);
        if (floorObjectAfter[0x4e23] != floorTargetX || floorObjectAfter[0x4e22] != floorTargetY ||
            floorObjectAfter[floorTargetCell + 2] != floorObjectIndex ||
            !floorObjectTrace.GetProperty("handlerCalls").EnumerateArray().Any(call =>
                call.GetProperty("species").GetByte() == 115 && call.GetProperty("handler").GetString() == "default"))
            throw new InvalidDataException("C2 native movement did not preserve the occupied floor object while entering its tile.");
        CompareMove(floorObjectTrace, floorObjectSource, floorObjectRecords);
        JsonElement emptyContentsTrace = floorObjectRoot.GetProperty("emptyContentsTrace");
        byte[] emptyContentsSource = Convert.FromHexString(emptyContentsTrace.GetProperty("sourceDataSegment").GetString()!);
        Dictionary<ushort, byte[]> emptyContentsRecords = ReadAllocations(emptyContentsTrace.GetProperty("sourceAllocations"));
        ushort emptyContentsHandle = ItemStore.Word(emptyContentsSource, 0x4a66 + floorObjectIndex * 2);
        if (emptyContentsTrace.GetProperty("nativeReturn").GetInt32() != 1 ||
            emptyContentsSource[0x4e23] != 29 || emptyContentsSource[0x4e22] != 32 ||
            ItemStore.Word(emptyContentsRecords[emptyContentsHandle], 0) != 0 ||
            ItemStore.Word(emptyContentsRecords[emptyContentsHandle], 2) != 0 ||
            emptyContentsTrace.GetProperty("randomCalls").GetArrayLength() != 0)
            throw new InvalidDataException("C2 empty floor-object contents trace has an invalid native source or path.");
        CompareMove(emptyContentsTrace, emptyContentsSource, emptyContentsRecords);
        foreach (JsonElement trace in floorObjectRoot.GetProperty("additionalTraces").EnumerateArray())
        {
            byte level = trace.GetProperty("level").GetByte();
            byte[] source = Convert.FromHexString(trace.GetProperty("sourceDataSegment").GetString()!);
            Dictionary<ushort, byte[]> records = ReadAllocations(trace.GetProperty("sourceAllocations"));
            byte objectIndex = trace.GetProperty("objectIndex").GetByte();
            int sourceX = trace.GetProperty("sourcePosition")[0].GetInt32();
            int sourceY = trace.GetProperty("sourcePosition")[1].GetInt32();
            int targetX = trace.GetProperty("destination")[0].GetInt32();
            int targetY = trace.GetProperty("destination")[1].GetInt32();
            int sourceCell = 0x0CF2 + (sourceY * 64 + sourceX) * 3;
            int targetCell = 0x0CF2 + (targetY * 64 + targetX) * 3;
            ushort objectHandle = ItemStore.Word(source, 0x4A66 + objectIndex * 2);
            byte[] mapObject = records[objectHandle];
            MapPosition? destination = MovementRules.GetDestination(trace.GetProperty("action").GetUInt16(),
                new MapPosition(checked((short)sourceX), checked((short)sourceY)));
            if (level is not (4 or 5) || ItemStore.Word(source, 0x0096) != level ||
                destination != new MapPosition(checked((short)targetX), checked((short)targetY)) ||
                source[sourceCell] != 1 || source[sourceCell + 2] != 0 || source[targetCell] != 1 ||
                source[targetCell + 2] != objectIndex || ItemStore.Word(mapObject, 0) != 0 ||
                ItemStore.Word(mapObject, 2) == 0 || !records.ContainsKey(ItemStore.Word(mapObject, 2)) ||
                trace.GetProperty("nativeReturn").GetInt32() != 1)
                throw new InvalidDataException($"C2 level-{level} floor-object movement source is invalid.");
            byte[] after = Convert.FromHexString(trace.GetProperty("dataSegment").GetString()!);
            if (after[0x4E23] != targetX || after[0x4E22] != targetY || after[targetCell + 2] != objectIndex)
                throw new InvalidDataException($"C2 level-{level} movement did not preserve the floor-object cell.");
            CompareMove(trace, source, records);
        }
        JsonElement stairTrace = root.GetProperty("stairApproachTrace");
        byte[] stairSourceData = Convert.FromHexString(stairTrace.GetProperty("sourceDataSegment").GetString()!);
        Dictionary<ushort, byte[]> stairSourceRecords = ReadAllocations(stairTrace.GetProperty("sourceAllocations"));
        int stairCell = 0x0cf2 + (38 * 64 + 35) * 3;
        if (stairTrace.GetProperty("action").GetUInt16() != 3 ||
            !stairTrace.GetProperty("stair").EnumerateArray().Select(value => value.GetByte()).SequenceEqual([(byte)35, (byte)38]) ||
            stairSourceData[0x4e23] != 34 || stairSourceData[0x4e22] != 38 ||
            stairSourceData[stairCell] != 0x13 || stairSourceData[stairCell + 2] != 0 ||
            stairTrace.GetProperty("randomCalls").GetArrayLength() != 0)
            throw new InvalidDataException("C2 stair-approach trace does not start beside the clear generated down stair.");
        byte[] stairAfter = Convert.FromHexString(stairTrace.GetProperty("dataSegment").GetString()!);
        if (stairTrace.GetProperty("nativeReturn").GetInt32() != 1 || stairAfter[0x4e23] != 35 || stairAfter[0x4e22] != 38)
            throw new InvalidDataException("C2 native stair approach did not move onto its recorded down stair.");
        CompareMove(stairTrace, stairSourceData, stairSourceRecords);
        JsonElement levelFourState = additionalStates.GetProperty("4");
        byte[] levelFourData = Convert.FromHexString(levelFourState.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> levelFourRecords = ReadAllocations(levelFourState.GetProperty("allocations"));
        var levelFourObjects = new Dictionary<byte, byte[]>();
        var levelFourHandles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(levelFourData, 0x4a66 + index * 2);
            if (handle == 0) continue;
            levelFourObjects.Add((byte)index, levelFourRecords[handle]);
            levelFourHandles.Add((byte)index, handle);
        }
        var levelFourWorld = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(levelFourData, ItemStore.Word(levelFourData, 0x4ef0), levelFourRecords),
            (short)ItemStore.Word(levelFourData, 0x0388), (short)ItemStore.Word(levelFourData, 0x038a),
            new(levelFourData[0x4e23], levelFourData[0x4e22]), levelFourObjects, levelFourHandles);
        var levelFourSession = new EpisodeTwoStartSession(games[1], levelFourWorld,
            importedPartOne: false, showPartOneStory: false, movementAllowed: true,
            generatedFloorNextHandle: levelFourState.GetProperty("nextHandle").GetUInt16());
        JsonElement[] levelFourSequence = root.GetProperty("levelFourSequence").EnumerateArray().ToArray();
        if (levelFourSequence.Length != 8)
            throw new InvalidDataException("C2 generated-level fixture lacks the eight-step level-four actor route.");
        byte previousLevelFourX = levelFourData[0x4e23], previousLevelFourY = levelFourData[0x4e22];
        bool hasNativeDrawingState = false;
        foreach (JsonElement step in levelFourSequence.Take(7))
        {
            EpisodeTwoMoveResult moved;
            try { moved = levelFourSession.Move(step.GetProperty("action").GetUInt16()); }
            catch (NotSupportedException exception)
            {
                throw new InvalidDataException($"C2 generated level-four active species97/115 action {step.GetProperty("action").GetUInt16()} reached an unrecovered actor path.", exception);
            }
            byte[] nativeData = Convert.FromHexString(step.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> nativeRecords = ReadAllocations(step.GetProperty("allocations"));
            byte[] managedData = levelFourSession.World.Player.Data;
            bool nativeMoved = nativeData[0x4e23] != previousLevelFourX || nativeData[0x4e22] != previousLevelFourY;
            bool hasDrawingCalls = step.GetProperty("userCalls").EnumerateArray()
                .Select(call => call.GetProperty("name").GetString()).ToHashSet()
                .IsSupersetOf(["SETRECT", "INVALIDATERECT"]);
            hasNativeDrawingState |= hasDrawingCalls;
            if (nativeMoved && !hasDrawingCalls)
                throw new InvalidDataException("C2 generated level-four moved step lacks its native drawing-call evidence.");
            bool recordsMatch = levelFourSession.World.Player.Items.Count == nativeRecords.Count && nativeRecords.All(pair =>
                levelFourSession.World.Player.Items.TryGetValue(pair.Key, out byte[]? current) &&
                (current.AsSpan().SequenceEqual(pair.Value) || hasNativeDrawingState && IsViewBuffer(levelFourData, pair.Key)));
            if (moved.Moved != nativeMoved || step.GetProperty("nativeReturn").GetInt32() != (nativeMoved ? 1 : 0) ||
                !LevelFourDataMatches(managedData, nativeData) || !recordsMatch)
            {
                int dataDifference = FirstDifferenceExceptLevelFourStack(managedData, nativeData);
                ushort? recordDifference = recordsMatch ? null : nativeRecords.Keys.FirstOrDefault(handle =>
                    !levelFourSession.World.Player.Items.TryGetValue(handle, out byte[]? current) ||
                    !(current.AsSpan().SequenceEqual(nativeRecords[handle]) || hasNativeDrawingState && IsViewBuffer(levelFourData, handle)));
                string dataValues = dataDifference < 0 ? "match" : $"{managedData[dataDifference]:x2}/{nativeData[dataDifference]:x2}";
                string recordValues = recordDifference is not { } handle || !levelFourSession.World.Player.Items.TryGetValue(handle, out byte[]? currentRecord)
                    ? "unavailable"
                    : $"+{FirstDifference(currentRecord, nativeRecords[handle], currentRecord.Length):X2} " +
                        $"{Convert.ToHexStringLower(currentRecord.AsSpan(0, Math.Min(30, currentRecord.Length)))}/" +
                        Convert.ToHexStringLower(nativeRecords[handle].AsSpan(0, Math.Min(30, nativeRecords[handle].Length)));
                throw new InvalidDataException($"C2 generated level-four sequence action {step.GetProperty("action").GetUInt16()} differs from native (move={moved.Moved}/{nativeMoved}, data=0x{dataDifference:X4} {dataValues}, record={(recordDifference.HasValue ? $"0x{recordDifference.Value:X4} {recordValues}" : "none")}).");
            }
            previousLevelFourX = nativeData[0x4e23]; previousLevelFourY = nativeData[0x4e22];
            if (step.GetProperty("nextHandle").GetUInt16() != levelFourSession.GeneratedFloorNextHandle)
                throw new InvalidDataException($"C2 level-four sequence action {step.GetProperty("action").GetUInt16()} next handle differs: {levelFourSession.GeneratedFloorNextHandle:x4}/{step.GetProperty("nextHandle").GetUInt16():x4}.");
        }
        JsonElement attackTrace = levelFourSequence[7];
        bool nativeSpecies97Attack = attackTrace.GetProperty("branchCalls").EnumerateArray().Any(call =>
            call.GetProperty("routine").GetString() == "4198" && call.GetProperty("species").GetByte() == 97) &&
            attackTrace.GetProperty("branchCalls").EnumerateArray().Any(call =>
                call.GetProperty("routine").GetString() == "4204" && call.GetProperty("species").GetByte() == 97);
        if (!nativeSpecies97Attack || attackTrace.GetProperty("nativeReturn").GetInt32() != 0)
            throw new InvalidDataException("C2 level-four final route step no longer captures the species97 attack branch.");
        JsonElement[] nativeAttackCalls = attackTrace.GetProperty("attackCalls").EnumerateArray().ToArray();
        if (!nativeAttackCalls.Select(call => call.GetProperty("routine").GetString())
                .SequenceEqual(["descriptor", "hit-test", "damage", "apply-damage"]) ||
            nativeAttackCalls[0].GetProperty("descriptor").GetString() != "022a0081" ||
            nativeAttackCalls[0].GetProperty("attackIndex").GetByte() != 1 ||
            nativeAttackCalls[0].GetProperty("descriptorCount").GetByte() != 2 ||
            nativeAttackCalls[3].GetProperty("applyDamage").GetUInt16() != 1)
            throw new InvalidDataException("C2 Manticore native attack call sequence or applied damage changed.");
        EpisodeTwoMoveResult attackMove;
        JsonElement attackSource = root.GetProperty("levelFourAttackSource");
        byte[] attackSourceData = Convert.FromHexString(attackSource.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> attackSourceRecords = ReadAllocations(attackSource.GetProperty("allocations"));
        bool attackInputRecordsMatch = levelFourSession.World.Player.Items.Count == attackSourceRecords.Count &&
            attackSourceRecords.All(pair => levelFourSession.World.Player.Items.TryGetValue(pair.Key, out byte[]? current) &&
                (current.AsSpan().SequenceEqual(pair.Value) || hasNativeDrawingState && IsViewBuffer(levelFourData, pair.Key)));
        if (!LevelFourDataMatches(levelFourSession.World.Player.Data, attackSourceData) || !attackInputRecordsMatch)
            throw new InvalidDataException("C2 sequential level-four route does not reach the captured Manticore attack input state.");
        try
        {
            attackMove = levelFourSession.Move(attackTrace.GetProperty("action").GetUInt16());
        }
        catch (NotSupportedException exception)
        {
            throw new InvalidDataException("C2 level-four species97 native attack did not execute its recovered descriptor.", exception);
        }
        byte[] attackNativeData = Convert.FromHexString(attackTrace.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> attackNativeRecords = ReadAllocations(attackTrace.GetProperty("allocations"));
        bool attackRecordsMatch = levelFourSession.World.Player.Items.Count == attackNativeRecords.Count && attackNativeRecords.All(pair =>
            levelFourSession.World.Player.Items.TryGetValue(pair.Key, out byte[]? current) &&
            (current.AsSpan().SequenceEqual(pair.Value) || hasNativeDrawingState && IsViewBuffer(levelFourData, pair.Key)));
        string nativeAttackMessage = string.Join("\n", attackTrace.GetProperty("statusCalls").EnumerateArray()
            .Select(call => call[1].GetString()).Where(message => message is not null));
        if (!attackMove.Moved) throw new InvalidDataException("C2 native Manticore attack step did not move the player.");
        if (attackMove.Message != nativeAttackMessage)
            throw new InvalidDataException($"C2 Manticore attack message differs: expected '{nativeAttackMessage}', got '{attackMove.Message}'.");
        int attackDifference = FirstDifference(levelFourSession.World.Player.Data, attackNativeData, 0x8000);
        if (attackDifference >= 0)
            throw new InvalidDataException($"C2 Manticore attack data differs at 0x{attackDifference:X}: expected 0x{attackNativeData[attackDifference]:X2}, got 0x{levelFourSession.World.Player.Data[attackDifference]:X2}.");
        if (!attackRecordsMatch)
        {
            ushort mismatch = attackNativeRecords.First(pair => !levelFourSession.World.Player.Items.TryGetValue(pair.Key, out byte[]? current) ||
                !(current.AsSpan().SequenceEqual(pair.Value) || hasNativeDrawingState && IsViewBuffer(levelFourData, pair.Key))).Key;
            throw new InvalidDataException($"C2 Manticore attack heap record 0x{mismatch:X4} differs from native.");
        }
        if (attackTrace.GetProperty("nextHandle").GetUInt16() != levelFourSession.GeneratedFloorNextHandle)
            throw new InvalidDataException($"C2 level-four Manticore attack next handle differs: {levelFourSession.GeneratedFloorNextHandle:x4}/{attackTrace.GetProperty("nextHandle").GetUInt16():x4}.");
        JsonElement[] stairRoute = root.GetProperty("levelFourStairRoute").EnumerateArray().ToArray();
        if (stairRoute.Length != 12 || Convert.FromHexString(stairRoute[^1].GetProperty("dataSegment").GetString()!)[0x4FCE] != 4)
            throw new InvalidDataException("C2 level-four stair route no longer captures the native Dust Elemental death boundary.");
        foreach (JsonElement step in stairRoute)
        {
            EpisodeTwoMoveResult result;
            try { result = levelFourSession.Move(step.GetProperty("action").GetUInt16()); }
            catch (NotSupportedException exception)
            {
                throw new InvalidDataException($"C2 level-four stair approach action {step.GetProperty("action").GetUInt16()} reached an unrecovered actor or movement path.", exception);
            }
            byte[] nativeData = Convert.FromHexString(step.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> nativeRecords = ReadAllocations(step.GetProperty("allocations"));
            bool recordsMatch = levelFourSession.World.Player.Items.Count == nativeRecords.Count &&
                nativeRecords.All(pair => levelFourSession.World.Player.Items.TryGetValue(pair.Key, out byte[]? current) &&
                    (current.AsSpan().SequenceEqual(pair.Value) || IsViewBuffer(levelFourData, pair.Key)));
            string message = string.Join("\n", step.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()).Where(value => value is not null));
            if (!levelFourSession.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(nativeData.AsSpan(0, 0x6000)) || !recordsMatch ||
                result.Message != (message.Length == 0 ? null : message))
            {
                int dataDifference = FirstDifference(levelFourSession.World.Player.Data, nativeData, 0x6000);
                ushort? heapDifference = nativeRecords.Keys.FirstOrDefault(handle =>
                    !levelFourSession.World.Player.Items.TryGetValue(handle, out byte[]? current) ||
                    !current.AsSpan().SequenceEqual(nativeRecords[handle]));
                string dataValues = dataDifference < 0 ? "match" :
                    $"0x{levelFourSession.World.Player.Data[dataDifference]:X2}/0x{nativeData[dataDifference]:X2}";
                string heapValues = heapDifference is not { } handle || !levelFourSession.World.Player.Items.TryGetValue(handle, out byte[]? currentHeap)
                    ? "unavailable"
                    : $"offset 0x{FirstDifference(currentHeap, nativeRecords[handle], Math.Min(currentHeap.Length, nativeRecords[handle].Length)):X}, values " +
                        $"0x{currentHeap[FirstDifference(currentHeap, nativeRecords[handle], Math.Min(currentHeap.Length, nativeRecords[handle].Length))]:X2}/" +
                        $"0x{nativeRecords[handle][FirstDifference(currentHeap, nativeRecords[handle], Math.Min(currentHeap.Length, nativeRecords[handle].Length))]:X2}; " +
                        $"{Convert.ToHexStringLower(currentHeap.AsSpan(0, Math.Min(16, currentHeap.Length)))}/" +
                        Convert.ToHexStringLower(nativeRecords[handle].AsSpan(0, Math.Min(16, nativeRecords[handle].Length)));
                throw new InvalidDataException($"C2 level-four stair approach action {step.GetProperty("action").GetUInt16()} differs: data {dataDifference:X4} {dataValues}, heap {heapDifference?.ToString("x4") ?? "none"} {heapValues}, nextHandle {levelFourSession.GeneratedFloorNextHandle?.ToString("x4") ?? "none"}/{step.GetProperty("nextHandle").GetUInt16():x4}, message '{result.Message}'/'{message}'.");
            }
        }
        if (levelFourSession.World.Player.Data[0x4FCE] != 4)
            throw new InvalidDataException("C2 native level-four route did not stop at its captured lethal Dust Elemental turn.");
        (uint Seed, short Resistance, short InputHealth, ushort? Damage, short Health, byte Phase, string? DeathReason, string Message)[] attackCases =
        [
            (0x7d00da22, 0, 10, null, 10, 1, null, "The Manticore missed you!"),
            (0x34c9b542, 0, 10, 8, 2, 1, null, "The Manticore bites you!"),
            (0x34c9b542, 1, 10, 4, 6, 1, null, "The Manticore bites you!\nYou resist the attack!"),
            (0xc7597597, -1, 10, 2, 8, 1, null, "The Manticore bites you!\nYou are vulnerable to the attack!"),
            (0x34c9b542, 0, 1, 8, -7, 4, "Killed by a Manticore", "The Manticore bites you!")
        ];
        JsonElement[] attackVariants = root.GetProperty("levelFourAttackVariants").EnumerateArray().ToArray();
        if (attackVariants.Length != attackCases.Length)
            throw new InvalidDataException("C2 Manticore fixture lacks the seeded hit, miss and resistance cases.");
        for (int index = 0; index < attackCases.Length; index++)
            CompareManticoreAttackVariant(games[1], attackSource, attackVariants[index], attackCases[index]);
        (byte Kind, bool Hidden, byte Dexterity, short Resistance, short Health, short ResultHealth, uint Random,
            byte Phase, string? DeathReason, ushort DeathSubject, byte Terrain, byte Flags, byte TrapState, string Message)[] trapCases =
        [
            (5, true, 0, 0, 100, 91, 0xe37e3706, 1, null, 0x16a, 0x23, 0x02, 0, "You are hit by falling rocks!"),
            (5, true, 255, 0, 100, 100, 0x92c55619, 1, null, 0x16a, 0x23, 0x02, 0, "You are barely missed by falling rocks!"),
            (5, true, 0, 1, 100, 96, 0xe37e3706, 1, null, 0x16a, 0x23, 0x02, 0, "You are hit by falling rocks!\nYou resist the attack!"),
            (5, true, 0, 0, 1, -8, 0xe37e3706, 4, "Killed by A deadfall", 0x16a, 0x23, 0x02, 0, "You are hit by falling rocks!"),
            (6, true, 0, 0, 100, 96, 0xe37e3706, 1, null, 0x1e1, 0x22, 0x03, 0x86, "You are hit by a dart!"),
            (6, true, 100, 0, 100, 100, 0x92c55619, 1, null, 0x1e1, 0x22, 0x03, 0x86, "You are barely missed by a dart!"),
            (6, true, 0, 0, 1, -3, 0xe37e3706, 4, "Killed by a dart trap", 0x1e1, 0x22, 0x03, 0x86, "You are hit by a dart!"),
            (2, true, 0, 0, 100, 94, 0xe37e3706, 1, null, 0x168, 0x22, 0x03, 0x82, "You are hit by an arrow!"),
            (2, true, 100, 0, 100, 100, 0x92c55619, 1, null, 0x168, 0x22, 0x03, 0x82, "You are barely missed by an arrow!"),
            (2, true, 0, 1, 100, 97, 0xe37e3706, 1, null, 0x168, 0x22, 0x03, 0x82, "You are hit by an arrow!\nYou resist the attack!"),
            (2, true, 0, 0, 1, -5, 0xe37e3706, 4, "Killed by An arrow trap", 0x168, 0x22, 0x03, 0x82, "You are hit by an arrow!"),
            (7, true, 0, 0, 100, 91, 0xe37e3706, 1, null, 0x167, 0x22, 0x03, 0x87, "You are hit by a scything blade!"),
            (7, true, 100, 0, 100, 100, 0x92c55619, 1, null, 0x167, 0x22, 0x03, 0x87, "You are barely missed by a scything blade!"),
            (7, true, 0, 1, 100, 96, 0xe37e3706, 1, null, 0x167, 0x22, 0x03, 0x87, "You are hit by a scything blade!\nYou resist the attack!"),
            (7, true, 0, 0, 1, -8, 0xe37e3706, 4, "Killed by A blade trap", 0x167, 0x22, 0x03, 0x87, "You are hit by a scything blade!"),
            (1, true, 255, 0, 100, 96, 0x92c55619, 1, null, 0x165, 0x22, 0x03, 0x81, "You fell into a pit!"),
            (1, true, 0, 1, 100, 98, 0x92c55619, 1, null, 0x165, 0x22, 0x03, 0x81, "You fell into a pit!\nYou resist the attack!"),
            (1, true, 0, 0, 1, -3, 0x92c55619, 4, "Killed by A pit", 0x165, 0x22, 0x03, 0x81, "You fell into a pit!"),
            (1, false, 0, 0, 100, 100, 0x92c55619, 1, null, 0x165, 0x22, 0x03, 0x01, "You carefully skirt the pit."),
            (1, false, 255, 0, 100, 94, 0xe37e3706, 1, null, 0x165, 0x22, 0x03, 0x01, "You slip skirting the pit!"),
            (1, false, 0, 1, 100, 100, 0x92c55619, 1, null, 0x165, 0x22, 0x03, 0x01, "You carefully skirt the pit."),
            (1, false, 0, 0, 100, 99, 0x1c5983f7, 1, null, 0x165, 0x22, 0x03, 0x01, "You slip skirting the pit!"),
            (4, true, 0, 0, 100, 98, 0x92c55619, 1, null, 0x169, 0x22, 0x03, 0x84, "You fell into a pool of water!"),
            (4, true, 0, 0, 1, -1, 0x92c55619, 4, "Killed by A deep pool of water", 0x169, 0x22, 0x03, 0x84, "You fell into a pool of water!"),
            (4, true, 0, 0, 100, 97, 0x92c55619, 1, null, 0x169, 0x22, 0x03, 0x84, "You fell into a pool of water!"),
            (8, true, 0, 0, 100, 94, 0x92c55619, 1, null, 0x166, 0x24, 0x02, 0x80, "You are engulfed in flames!"),
            (8, true, 0, 0, 1, -5, 0x92c55619, 4, "Killed by A fire trap", 0x166, 0x24, 0x02, 0x80, "You are engulfed in flames!"),
            (8, true, 0, 1, 100, 97, 0x92c55619, 1, null, 0x166, 0x24, 0x02, 0x80, "You are engulfed in flames!\nYou resist the attack!"),
            (9, true, 0, 0, 100, 95, 0x92c55619, 1, null, 0x1e2, 0x22, 0x03, 0x89, "You are sprayed with acid!"),
            (9, true, 0, 0, 1, -4, 0x92c55619, 4, "Killed by an acid trap", 0x1e2, 0x22, 0x03, 0x89, "You are sprayed with acid!"),
            (10, true, 0, 0, 100, 94, 0x92c55619, 1, null, 0x1e0, 0x25, 0x02, 0x80, "You trigger a hidden glyph!"),
            (10, true, 0, 0, 1, -5, 0x92c55619, 4, "Killed by a glyph of warding", 0x1e0, 0x25, 0x02, 0x80, "You trigger a hidden glyph!"),
            (10, true, 0, 1, 100, 97, 0x92c55619, 1, null, 0x1e0, 0x25, 0x02, 0x80, "You trigger a hidden glyph!\nYou resist the attack!"),
            (10, true, 0, 0, 100, 99, 0x00010dce, 1, null, 0x1e0, 0x25, 0x02, 0x80, "You trigger a hidden glyph!"),
            (10, true, 0, 0, 100, 90, 0xe6671687, 1, null, 0x1e0, 0x25, 0x02, 0x80, "You trigger a hidden glyph!"),
            (10, true, 0, 2, 100, 99, 0x92c55619, 1, null, 0x1e0, 0x25, 0x02, 0x80, "You trigger a hidden glyph!\nYou resist the attack!"),
            (10, true, 0, -1, 100, 100, 0x92c55619, 1, null, 0x1e0, 0x25, 0x02, 0x80, "You trigger a hidden glyph!\nYou resist the attack!")
        ];
        JsonElement[] trapVariants = root.GetProperty("trapTraces").EnumerateArray().ToArray();
        if (trapVariants.Length != trapCases.Length + 22)
            throw new InvalidDataException("C2 generated-floor trap fixture lacks the captured kind-one through eleven, glyph and trapdoor outcomes.");
        for (int index = 0; index < trapCases.Length; index++)
            CompareGeneratedTrap(games[1], trapVariants[index], trapCases[index]);
        for (int index = trapCases.Length; index < trapVariants.Length - 17; index++)
            CompareGeneratedTeleportTrap(games[1], trapVariants[index]);
        CompareGeneratedTrapdoor(games[1], trapVariants[^17], 0, 4);
        CompareGeneratedTrapdoor(games[1], trapVariants[^16], 0x01010101, 5);
        CompareGeneratedTrapdoor(games[1], trapVariants[^15], 0x392456de, 5);
        foreach (JsonElement glyph in trapVariants[^14..^1]) CompareGeneratedGlyph(games[1], glyph);
        RequireGeneratedTrapRefusal(games[1], trapVariants[^1], 22);
        string poisonGasPath = Path.Combine(Path.GetDirectoryName(path)!, "episode-2-generated-kind13-poison-gas-oracle.json.gz");
        byte[] poisonGasBytes = File.ReadAllBytes(poisonGasPath);
        if (Convert.ToHexStringLower(SHA256.HashData(poisonGasBytes)) != "1ac94b60e90f4d5f9f04a55c645a1642526216e3808113e9155682328630c199")
            throw new InvalidDataException("C2 generated kind-thirteen poison-gas fixture bytes changed.");
        using (var poisonGasGzip = new GZipStream(File.OpenRead(poisonGasPath), CompressionMode.Decompress))
        using (var poisonGasDocument = JsonDocument.Parse(poisonGasGzip))
        {
            JsonElement poisonGasRoot = poisonGasDocument.RootElement;
            if (poisonGasRoot.GetProperty("sourceSha256").GetString() != SourceHash ||
                poisonGasRoot.GetProperty("generatedLevelSha256").GetString() !=
                    "82e68831f4177a206a7b7946935e0f53c68f7d653a399b1c454d8d4e0212e792" ||
                poisonGasRoot.GetProperty("resultSha256").GetString() !=
                    "e576bd248b7194ec58e8c555052722b06dcf4626d51bc9a05064ff67f3de8262")
                throw new InvalidDataException("C2 generated kind-thirteen poison-gas fixture lineage changed.");
            JsonElement gasSources = poisonGasRoot.GetProperty("generatedLevelSha256ByLevel");
            CompareGeneratedPoisonGas(games[1], poisonGasRoot.GetProperty("trace"));
            foreach ((string Name, int Actors, int Handlers) in new[]
            {
                ("actorfulTrace", 6, 12), ("actorfulLevel4Trace", 15, 30), ("actorfulLevel5Trace", 3, 6)
            })
            {
                JsonElement actorfulGasTrace = poisonGasRoot.GetProperty(Name);
                if (actorfulGasTrace.GetProperty("generatedLevelSha256").GetString() !=
                        gasSources.GetProperty(actorfulGasTrace.GetProperty("level").GetUInt16().ToString()).GetString() ||
                    actorfulGasTrace.GetProperty("isolatedScheduler").GetProperty("actorCount").GetInt32() != Actors ||
                    actorfulGasTrace.GetProperty("nativePreActorTurn").ValueKind != JsonValueKind.Object ||
                    actorfulGasTrace.GetProperty("handlerCalls").GetArrayLength() != Handlers)
                    throw new InvalidDataException($"C2 generated kind-thirteen actorful level-{actorfulGasTrace.GetProperty("level").GetUInt16()} trap fixture is incomplete.");
                CompareGeneratedPoisonGas(games[1], actorfulGasTrace);
            }
        }
        string naturalTrapsPath = Path.Combine(Path.GetDirectoryName(path)!, "episode-2-generated-level-three-natural-traps-oracle.json.gz");
        byte[] naturalTrapsBytes = File.ReadAllBytes(naturalTrapsPath);
        if (Convert.ToHexStringLower(SHA256.HashData(naturalTrapsBytes)) !=
            "b5528ab32ecb03e40abad0a4e7128974ef11c12c5e0fa641189875f9ac8c8731")
            throw new InvalidDataException("C2 generated level-three natural lightning/cold trap fixture bytes changed.");
        using (var naturalTrapsGzip = new GZipStream(File.OpenRead(naturalTrapsPath), CompressionMode.Decompress))
        using (var naturalTrapsDocument = JsonDocument.Parse(naturalTrapsGzip))
        {
            JsonElement naturalTrapsRoot = naturalTrapsDocument.RootElement;
            if (naturalTrapsRoot.GetProperty("sourceSha256").GetString() != SourceHash ||
                naturalTrapsRoot.GetProperty("generatedLevelSha256").GetString() !=
                    "67bdd5de432db3eb0361618b117d9f4dc4070f4eb984cad9b53e2e481073c283" ||
                naturalTrapsRoot.GetProperty("resultSha256").GetString() !=
                    "fba0a6b32cabed055cd102fc011076ab8854a66cb33f867734cc0d91a3179671")
                throw new InvalidDataException("C2 generated level-three natural trap fixture lineage changed.");
            JsonElement[] naturalTrapTraces = naturalTrapsRoot.GetProperty("traces").EnumerateArray().ToArray();
            if (naturalTrapTraces.Length != 4 ||
                naturalTrapTraces[2].GetProperty("isolatedScheduler").GetProperty("actorCount").GetInt32() != 10 ||
                naturalTrapTraces[2].GetProperty("handlerCalls").GetArrayLength() != 19 ||
                naturalTrapTraces[3].GetProperty("isolatedScheduler").GetProperty("actorCount").GetInt32() != 10 ||
                naturalTrapTraces[3].GetProperty("handlerCalls").GetArrayLength() != 19)
                throw new InvalidDataException("C2 generated level-three natural trap fixture is incomplete.");
            CompareNaturalGeneratedTrap(games[1], naturalTrapTraces[0], 16);
            CompareNaturalGeneratedTrap(games[1], naturalTrapTraces[1], 17);
            CompareNaturalGeneratedTrap(games[1], naturalTrapTraces[2], 16);
            CompareNaturalGeneratedTrap(games[1], naturalTrapTraces[3], 17);
        }
        string kind15Path = Path.Combine(Path.GetDirectoryName(path)!, "episode-2-generated-level-three-kind15-oracle.json.gz");
        byte[] kind15Bytes = File.ReadAllBytes(kind15Path);
        if (Convert.ToHexStringLower(SHA256.HashData(kind15Bytes)) != Kind15FixtureHash)
            throw new InvalidDataException("C2 generated level-three kind-fifteen trap fixture bytes changed.");
        using (var kind15Gzip = new GZipStream(new MemoryStream(kind15Bytes), CompressionMode.Decompress))
        using (var kind15Document = JsonDocument.Parse(kind15Gzip))
        {
            JsonElement kind15Root = kind15Document.RootElement;
            if (kind15Root.GetProperty("sourceSha256").GetString() != SourceHash ||
                kind15Root.GetProperty("resultSha256").GetString() !=
                    "d2dcd8023e8e5dd9337e8b2ae9570cd4571dc3b02eb74719160c271745e568bc")
                throw new InvalidDataException("C2 generated level-three kind-fifteen trap fixture lineage changed.");
            JsonElement[] kind15Traces = kind15Root.GetProperty("traces").EnumerateArray().ToArray();
            JsonElement kind15Sources = kind15Root.GetProperty("generatedLevelSha256ByLevel");
            if (kind15Traces.Length != 8 || kind15Traces.Any(trace =>
                    trace.GetProperty("floorLoaderCalls").GetArrayLength() != 0 ||
                    trace.GetProperty("nativeGeneratorInput").ValueKind != JsonValueKind.Null ||
                    trace.GetProperty("nativeGeneratorOutput").ValueKind != JsonValueKind.Null ||
                    trace.GetProperty("generatedLevelSha256").GetString() != kind15Sources.GetProperty(trace.GetProperty("level").GetUInt16().ToString()).GetString()))
                throw new InvalidDataException("C2 generated level-three kind-fifteen trap fixture is incomplete.");
            int[] kind15ActorCounts = [8, 14, 9];
            int[] kind15HandlerCounts = [16, 27, 18];
            for (int index = 0; index < kind15ActorCounts.Length; index++)
                if (kind15Traces[5 + index].GetProperty("isolatedScheduler").GetProperty("actorCount").GetInt32() != kind15ActorCounts[index] ||
                    kind15Traces[5 + index].GetProperty("handlerCalls").GetArrayLength() != kind15HandlerCounts[index])
                    throw new InvalidDataException("C2 generated kind-fifteen actor turn fixture changed.");
            foreach (JsonElement kind15Trace in kind15Traces) CompareNaturalGeneratedTrap(games[1], kind15Trace, 15);
        }
        string kind20Path = Path.Combine(Path.GetDirectoryName(path)!, "episode-2-generated-level-three-kind20-oracle.json.gz");
        byte[] kind20Bytes = File.ReadAllBytes(kind20Path);
        if (Convert.ToHexStringLower(SHA256.HashData(kind20Bytes)) !=
            "6e37ae377527eb407e3ff5b8cc80a506249b4fa36a2d4aaf43f07fc42c4a5f29")
            throw new InvalidDataException("C2 generated level-three kind-twenty trap fixture bytes changed.");
        using (var kind20Gzip = new GZipStream(new MemoryStream(kind20Bytes), CompressionMode.Decompress))
        using (var kind20Document = JsonDocument.Parse(kind20Gzip))
        {
            JsonElement kind20Root = kind20Document.RootElement;
            if (kind20Root.GetProperty("sourceSha256").GetString() != SourceHash ||
                kind20Root.GetProperty("resultSha256").GetString() !=
                    "616e01b0d66b69144c023f40d1eb22afa5321cde14a35f59bb6408ae2c2a5acc")
                throw new InvalidDataException("C2 generated level-three kind-twenty trap fixture lineage changed.");
            JsonElement[] kind20Traces = kind20Root.GetProperty("traces").EnumerateArray().ToArray();
            JsonElement kind20Sources = kind20Root.GetProperty("generatedLevelSha256ByLevel");
            ushort[] kind20Levels = [3, 3, 3, 3, 3, 3, 4, 5];
            ushort[] kind20Mana = [5, 0, 1, 2, 8, 13, 5, 5];
            int?[] kind20Bounds = [2, null, 0, 1, 4, 6, 2, 2];
            if (kind20Traces.Length != kind20Mana.Length + 3 || kind20Traces.Take(kind20Mana.Length).Where((trace, index) =>
                    trace.GetProperty("level").GetUInt16() != kind20Levels[index] ||
                    ItemStore.Word(Convert.FromHexString(trace.GetProperty("sourceDataSegment").GetString()!), 0x4e06) != kind20Mana[index] ||
                    (trace.GetProperty("randomCalls").GetArrayLength() == 0 ? null : trace.GetProperty("randomCalls")[0].GetProperty("bound").GetInt32()) != kind20Bounds[index] ||
                    trace.GetProperty("trapKind").GetByte() != 20 || trace.GetProperty("isolatedScheduler").GetProperty("actorCount").GetInt32() != 0 ||
                    trace.GetProperty("floorLoaderCalls").GetArrayLength() != 0 ||
                    trace.GetProperty("nativeGeneratorInput").ValueKind != JsonValueKind.Null ||
                    trace.GetProperty("nativeGeneratorOutput").ValueKind != JsonValueKind.Null ||
                    trace.GetProperty("generatedLevelSha256").GetString() != kind20Sources.GetProperty(trace.GetProperty("level").GetUInt16().ToString()).GetString()).Any())
                throw new InvalidDataException("C2 generated level-three kind-twenty trap fixture is incomplete.");
            int[] kind20ActorCounts = [10, 11, 10];
            int[] kind20HandlerCounts = [19, 21, 20];
            for (int index = 0; index < kind20ActorCounts.Length; index++)
                if (kind20Traces[kind20Mana.Length + index].GetProperty("isolatedScheduler").GetProperty("actorCount").GetInt32() != kind20ActorCounts[index] ||
                    kind20Traces[kind20Mana.Length + index].GetProperty("handlerCalls").GetArrayLength() != kind20HandlerCounts[index])
                    throw new InvalidDataException("C2 generated kind-twenty actor turn fixture changed.");
            foreach (JsonElement kind20Trace in kind20Traces) CompareNaturalGeneratedTrap(games[1], kind20Trace, 20);
        }
        string kind22Path = Path.Combine(Path.GetDirectoryName(path)!, "episode-2-generated-kind22-trapdoor-oracle.json.gz");
        byte[] kind22Bytes = File.ReadAllBytes(kind22Path);
        if (Convert.ToHexStringLower(SHA256.HashData(kind22Bytes)) !=
            "4380b6736e52ae35335f26677680543963b200ad3f91a0d6eb61f73ba9297e53")
            throw new InvalidDataException("C2 natural kind-22 trapdoor fixture bytes changed.");
        using (var kind22Gzip = new GZipStream(new MemoryStream(kind22Bytes), CompressionMode.Decompress))
        using (var kind22Document = JsonDocument.Parse(kind22Gzip))
        {
            JsonElement kind22Root = kind22Document.RootElement;
            if (kind22Root.GetProperty("sourceSha256").GetString() != SourceHash ||
                kind22Root.GetProperty("baseFixtureSha256").GetString() != FixtureHash ||
                kind22Root.GetProperty("resultSha256").GetString() !=
                    "f38cb5e50ce0f934bc4406d21216aa467de2202853a8e59c8dc88d98e0d75817")
                throw new InvalidDataException("C2 natural kind-22 trapdoor fixture lineage changed.");
            CompareGeneratedFallingTrapdoor(games[1], kind22Root.GetProperty("trace"));
        }
        string kind12Path = Path.Combine(Path.GetDirectoryName(path)!, "episode-2-generated-kind12-trap-oracle.json.gz");
        byte[] kind12Bytes = File.ReadAllBytes(kind12Path);
        if (Convert.ToHexStringLower(SHA256.HashData(kind12Bytes)) != Kind12FixtureHash)
            throw new InvalidDataException("C2 generated kind-twelve trap fixture bytes changed.");
        using (var kind12Gzip = new GZipStream(new MemoryStream(kind12Bytes), CompressionMode.Decompress))
        using (var kind12Document = JsonDocument.Parse(kind12Gzip))
        {
            JsonElement kind12Root = kind12Document.RootElement;
            if (kind12Root.GetProperty("sourceSha256").GetString() != SourceHash ||
                kind12Root.GetProperty("baseFixtureSha256").GetString() != BaseFixtureHash ||
                kind12Root.GetProperty("generatedLevelSha256").GetString() !=
                    "315a7cae74caa6a5999eb53d521397f5a588aebe5ad5556857dcc0f1e6cd3181" ||
                kind12Root.GetProperty("generatedLevelSha256ByLevel").GetProperty("4").GetString() !=
                    "ed019f404a42a5e0aacfb02252be4ce767dfda86f75d29a6d9f2b84062700f90" ||
                kind12Root.GetProperty("generatedLevelSha256ByLevel").GetProperty("5").GetString() !=
                    "25e6a28d2204c6481bcfd49c87d886b3a41a5dc51c05a75d9718da1b17fdefe0" ||
                kind12Root.GetProperty("resultSha256").GetString() !=
                    "6d123566aa1539e61210eee2622e59f51a567b4e0ebfe91ba71000fcc2144f2f")
                throw new InvalidDataException("C2 generated kind-twelve trap fixture lineage changed.");
            CompareGeneratedTrap(games[1], kind12Root.GetProperty("trace"),
                (12, true, 0, 0, 100, 100, 0x12345678, 1, null, 0, 0x22, 0x23, 0x8c,
                    "A cloud of gas surrounds you!\nYou fall asleep!"));
            CompareGeneratedKind12Actorful(games[1], kind12Root.GetProperty("actorfulTrace"), 3, 8, 16);
            CompareGeneratedKind12Actorful(games[1], kind12Root.GetProperty("actorfulLevel4Trace"), 4, 11, 21);
            CompareGeneratedKind12Actorful(games[1], kind12Root.GetProperty("actorfulLevel5Trace"), 5, 9, 18);
        }
        string timeEffectTrapPath = Path.Combine(Path.GetDirectoryName(path)!, "episode-2-generated-time-effect-traps-oracle.json.gz");
        byte[] timeEffectTrapBytes = File.ReadAllBytes(timeEffectTrapPath);
        if (Convert.ToHexStringLower(SHA256.HashData(timeEffectTrapBytes)) != TimeEffectTrapFixtureHash)
            throw new InvalidDataException("C2 generated time-effect trap fixture bytes changed.");
        using (var timeEffectTrapGzip = new GZipStream(new MemoryStream(timeEffectTrapBytes), CompressionMode.Decompress))
        using (var timeEffectTrapDocument = JsonDocument.Parse(timeEffectTrapGzip))
        {
            JsonElement timeEffectRoot = timeEffectTrapDocument.RootElement;
            if (timeEffectRoot.GetProperty("sourceSha256").GetString() != SourceHash ||
                timeEffectRoot.GetProperty("baseFixtureSha256").GetString() != BaseFixtureHash ||
                timeEffectRoot.GetProperty("resultSha256").GetString() !=
                    "1f0a2e6109030831a334c41324f37247f168fc10aa687af1e85289cd9dc97bfa")
                throw new InvalidDataException("C2 generated time-effect trap fixture lineage changed.");
            string[] generatedLevelHashes = [
                "d97aa3c5c7c35f49bc4a7426a9da9191c8e4fc7a62ca8c823aa6a8fcecc54c70",
                "a5d0b06bc7ad58814e95a9779d417e6944a1a6110d676174d380328504e56111",
                "ed019f404a42a5e0aacfb02252be4ce767dfda86f75d29a6d9f2b84062700f90",
                "ed019f404a42a5e0aacfb02252be4ce767dfda86f75d29a6d9f2b84062700f90",
                "133c4bad47fa6ba7ea627bd533390a04d565c607c8a0d2f89cf9d0075fe230a5",
                "25e6a28d2204c6481bcfd49c87d886b3a41a5dc51c05a75d9718da1b17fdefe0"];
            (byte Kind, byte Terrain, byte Flags, byte TrapState, string Message)[] outcomes = [
                (14, 0x3d, 0x27, 0x8e, "A cloud of gas surrounds you!\nYou feel slower"),
                (18, 0x25, 0x02, 0x00, "You trigger a hidden glyph!\nYou feel slower"),
                (14, 0x3d, 0x27, 0x8e, "A cloud of gas surrounds you!\nYou feel slower"),
                (18, 0x25, 0x02, 0x00, "You trigger a hidden glyph!\nYou feel slower"),
                (14, 0x22, 0x03, 0x8e, "A cloud of gas surrounds you!\nYou feel slower"),
                (18, 0x25, 0x02, 0x00, "You trigger a hidden glyph!\nYou feel slower")];
            JsonElement[] traces = timeEffectRoot.GetProperty("traces").EnumerateArray().ToArray();
            if (traces.Length != outcomes.Length) throw new InvalidDataException("C2 generated time-effect trap trace count changed.");
            for (int index = 0; index < traces.Length; index++)
            {
                JsonElement trace = traces[index];
                if (trace.GetProperty("generatedLevelSha256").GetString() != generatedLevelHashes[index])
                    throw new InvalidDataException("C2 generated time-effect trap map lineage changed.");
                var outcome = outcomes[index];
                CompareGeneratedTrap(games[1], trace,
                    (outcome.Kind, true, 0, 0, 100, 100, 0x12345678, 0, null, 0,
                        outcome.Terrain, outcome.Flags, outcome.TrapState, outcome.Message));
            }
            JsonElement[] actorfulTraces = timeEffectRoot.GetProperty("actorfulTraces").EnumerateArray().ToArray();
            if (actorfulTraces.Length != outcomes.Length)
                throw new InvalidDataException("C2 actorful generated time-effect trap trace count changed.");
            int[] actorCounts = [8, 3, 11, 11, 3, 9];
            int[] handlerCounts = [16, 6, 21, 21, 6, 18];
            for (int index = 0; index < actorfulTraces.Length; index++)
            {
                JsonElement trace = actorfulTraces[index];
                if (trace.GetProperty("generatedLevelSha256").GetString() != generatedLevelHashes[index])
                    throw new InvalidDataException("C2 actorful generated time-effect trap map lineage changed.");
                if (trace.GetProperty("isolatedScheduler").GetProperty("actorCount").GetInt32() != actorCounts[index] ||
                    trace.GetProperty("handlerCalls").GetArrayLength() != handlerCounts[index])
                    throw new InvalidDataException("C2 actorful generated time-effect trap scheduler trace changed.");
                var outcome = outcomes[index];
                byte[] nativeData = Convert.FromHexString(trace.GetProperty("dataSegment").GetString()!);
                CompareGeneratedTrap(games[1], trace,
                    (outcome.Kind, true, 0, 0, 100, 100, ItemStore.Read32(nativeData, 0x4fca), 0, null, 0,
                        outcome.Terrain, outcome.Flags, outcome.TrapState, outcome.Message));
            }
            string[] alternateMapHashes = [
                "f38d276c8ac7a8293ec367578b4a21f83d64587b98ce9178e52ed9f3f245959a",
                "60c9d044ab262998a077e1d2d796e1d482555045a15531c04c94f6adb32be6ca",
                "a5d0b06bc7ad58814e95a9779d417e6944a1a6110d676174d380328504e56111",
                "610a21c85ffb862e9c46ca0a1d8e2b60d8942872effbabfc0b8d21c02aceadee"];
            int[] alternateActorCounts = [4, 10, 3, 11];
            int[] alternateHandlerCounts = [8, 19, 6, 21];
            byte[] alternateKinds = [14, 14, 14, 18];
            byte[] alternateFlags = [0x03, 0x03, 0x23, 0x02];
            JsonElement[] alternateTraces = timeEffectRoot.GetProperty("alternateActorfulTraces").EnumerateArray().ToArray();
            if (alternateTraces.Length != alternateMapHashes.Length)
                throw new InvalidDataException("C2 alternate actorful time-effect trap trace count changed.");
            for (int index = 0; index < alternateTraces.Length; index++)
            {
                JsonElement trace = alternateTraces[index];
                if (trace.GetProperty("generatedLevelSha256").GetString() != alternateMapHashes[index] ||
                    trace.GetProperty("trapKind").GetByte() != alternateKinds[index] ||
                    trace.GetProperty("isolatedScheduler").GetProperty("actorCount").GetInt32() != alternateActorCounts[index] ||
                    trace.GetProperty("handlerCalls").GetArrayLength() != alternateHandlerCounts[index])
                    throw new InvalidDataException("C2 alternate actorful time-effect trap lineage or scheduler changed.");
                byte kind = trace.GetProperty("trapKind").GetByte();
                var outcome = kind == 14
                    ? (Kind: (byte)14, Terrain: (byte)0x22, Flags: (byte)0x03, TrapState: (byte)0x8e,
                        Message: "A cloud of gas surrounds you!\nYou feel slower")
                    : (Kind: (byte)18, Terrain: (byte)0x25, Flags: (byte)0x02, TrapState: (byte)0x00,
                        Message: "You trigger a hidden glyph!\nYou feel slower");
                byte[] nativeData = Convert.FromHexString(trace.GetProperty("dataSegment").GetString()!);
                CompareGeneratedTrap(games[1], trace,
                    (outcome.Kind, true, 0, 0, 100, 100, ItemStore.Read32(nativeData, 0x4fca), 0, null, 0,
                        outcome.Terrain, alternateFlags[index], outcome.TrapState, outcome.Message));
            }
            Console.WriteLine("PASS C2 generated time-effect traps: six isolated, six primary actorful and four alternate-map actorful kind-14/18 cases.");
        }
        byte[] guardedData = initialData.ToArray();
        int northCell = 0x0CF2 + (31 * 64 + 59) * 3;
        guardedData[northCell + 1] |= 1;
        Dictionary<ushort, byte[]> guardedRecords = initialRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        ushort guardedPlayer = ItemStore.Word(guardedData, 0x4EF0);
        var guardedWorld = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(guardedData, guardedPlayer, guardedRecords),
            (short)ItemStore.Word(guardedData, 0x0388), (short)ItemStore.Word(guardedData, 0x038A),
            new(guardedData[0x4E23], guardedData[0x4E22]),
            new Dictionary<byte, byte[]>(), new Dictionary<byte, ushort>());
        var guardedSession = new EpisodeTwoStartSession(games[1], guardedWorld, importedPartOne: false, showPartOneStory: false);
        byte[] guardedBefore = guardedData.ToArray();
        try
        {
            guardedSession.Move(1);
            throw new InvalidDataException("C2 generated-floor movement accepted a tile event without its recovered handler.");
        }
        catch (NotSupportedException) { }
        if (!guardedData.AsSpan().SequenceEqual(guardedBefore))
            throw new InvalidDataException("C2 generated-floor event refusal mutated the source world.");
        byte[] stairData = initialData.ToArray();
        int downStair = 0x3da2 + 5 * 36 + 2 * 4;
        stairData[0x4e22] = stairData[downStair]; stairData[0x4e23] = stairData[downStair + 1];
        var stairWorld = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(stairData, ItemStore.Word(stairData, 0x4ef0),
                initialRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray())),
            (short)ItemStore.Word(stairData, 0x0388), (short)ItemStore.Word(stairData, 0x038a),
            new(stairData[0x4e23], stairData[0x4e22]), new Dictionary<byte, byte[]>(), new Dictionary<byte, ushort>());
        var stairSession = new EpisodeTwoStartSession(games[1], stairWorld, importedPartOne: false, showPartOneStory: false);
        byte[] stairBefore = stairData.ToArray();
        try
        {
            stairSession.Move(10);
            throw new InvalidDataException("C2 uncaptured level-five state entered the level-six stair path.");
        }
        catch (NotSupportedException exception) when (exception.Message ==
            "C2 level-six stair entry is recovered only for the captured level-five source state and complete map-object table.") { }
        if (!stairData.AsSpan().SequenceEqual(stairBefore))
            throw new InvalidDataException("C2 generated stair refusal mutated the source world.");
        if (!root.GetProperty("limitations").EnumerateArray().Any(item => item.GetString()!.Contains("do not establish other seeds", StringComparison.Ordinal)))
            throw new InvalidDataException("C2 generated-level movement fixture no longer states its captured scope.");
        VerifySpeciesOneDefaultTurn(games[1]);
        VerifySpecies96Turns(games[1]);
        CheckCapturedLevelNineFirstMovement(games[1]);
        CheckCapturedLevelNineFollowupMovement(games[1]);
        CheckCapturedLevelTenTrapdoorMovement(games[1]);
        CheckCapturedLevelTenStep(games[1]);
        Console.WriteLine("PASS C2 generated-level movement: native level-three movement onto an ordinary floor-item object preserves its inventory and heap; 22 scene states across levels3–5, captured level-five route, full level-four route, seeded attacks, traps, actor relocation and movement; level-ten actions one through four match native.");
    }

    static void MatchViewportScroll(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-generated-viewport-scroll-oracle.json.gz"));
        if (Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))) != ViewportFixtureHash)
            throw new InvalidDataException("C2 generated viewport scroll fixture bytes changed.");
        using var file = File.OpenRead(path);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip);
        JsonElement root = fixture.RootElement;
        if (image.Sha256 != root.GetProperty("sourceSha256").GetString() || root.GetProperty("cases").GetArrayLength() != 12)
            throw new InvalidDataException("C2 generated viewport scroll fixture identity or case count changed.");
        JsonElement slice = root.GetProperty("instructionSlice");
        byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
        int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
        if (Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) != slice.GetProperty("sha256").GetString())
            throw new InvalidDataException("C2 native viewport helper instruction slice changed.");

        int[] words = [0x3D92, 0x4CEE, 0x4EE4, 0x3D06];
        foreach (JsonElement trace in root.GetProperty("cases").EnumerateArray())
        {
            byte[] input = Convert.FromHexString(trace.GetProperty("inputData").GetString()!);
            byte[] expected = Convert.FromHexString(trace.GetProperty("outputData").GetString()!);
            byte[] actual = input.ToArray();
            byte[] position = trace.GetProperty("position").EnumerateArray().Select(value => value.GetByte()).ToArray();
            actual[0x4E24] = input[0x4E22]; actual[0x4E25] = input[0x4E23];
            actual[0x4E23] = position[0]; actual[0x4E22] = position[1];
            EpisodeTwoPhaseDoorRules.UpdateViewport(actual, position[0], position[1], 64, 64);
            if (!words.All(address => actual.AsSpan(address, 2).SequenceEqual(expected.AsSpan(address, 2))) ||
                !actual.AsSpan(0x4E22, 4).SequenceEqual(expected.AsSpan(0x4E22, 4)))
                throw new InvalidDataException($"C2 native generated viewport update differs for {trace.GetProperty("name").GetString()}.");
        }
        Console.WriteLine("PASS C2 generated viewport movement: native 1028:0464 scroll bounds and position match all12 edge/clamp cases.");
    }

    static void CheckCapturedLevelTenTrapdoorMovement(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-ten-trapdoor-movement-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) !=
            "b04a275ed05bee678f9350d18aa42ad8a738a368bddfdc99f59cdf95c17f0744")
            throw new InvalidDataException("C2 level-ten trapdoor movement fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement, arrival = root.GetProperty("arrivalState");
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("builderFixtureSha256").GetString() !=
                "e02d13de4949f552b51a489a029d2d5ca427fe7b38d766e54dfb26d775426132" ||
            root.GetProperty("fixtureSha256").GetString() !=
                "9ef92317dd054916992851fe800b4112c2427121af2b9ff893dddd723dfa44a7")
            throw new InvalidDataException("C2 level-ten trapdoor movement fixture targets another native arrival.");
        byte[] sourceData = Convert.FromHexString(arrival.GetProperty("dataSegment").GetString()!);
        if (ItemStore.Word(sourceData, 0x0096) != 10 || ItemStore.Read32(sourceData, 0x4f70) != 0xee87675e ||
            arrival.GetProperty("allocations").GetArrayLength() != 107)
            throw new InvalidDataException("C2 level-ten trapdoor movement source no longer matches its native arrival.");
        Dictionary<ushort, byte[]> caches = arrival.GetProperty("globalAllocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        int matched = 0;
        foreach (JsonElement trace in root.GetProperty("traces").EnumerateArray())
        {
            ushort action = trace.GetProperty("action").GetUInt16();
            byte[] actionData = sourceData.ToArray();
            Dictionary<ushort, byte[]> sourceRecords = ReadAllocations(arrival.GetProperty("allocations"));
            Dictionary<byte, byte[]> objects = new();
            Dictionary<byte, ushort> handles = new();
            for (int index = 1; index <= byte.MaxValue; index++)
            {
                ushort handle = ItemStore.Word(actionData, 0x4a66 + index * 2);
                if (handle == 0) continue;
                if (!sourceRecords.TryGetValue(handle, out byte[]? record))
                    throw new InvalidDataException("C2 trapdoor arrival references a missing map-object allocation.");
                objects.Add((byte)index, record);
                handles.Add((byte)index, handle);
            }
            var world = new RecoveredEpisodeTwoStartWorld(
                new RecoveredEpisodeTwoNewPlayer(actionData, ItemStore.Word(actionData, 0x4ef0), sourceRecords),
                (short)ItemStore.Word(actionData, 0x0388), (short)ItemStore.Word(actionData, 0x038a),
                new(actionData[0x4e23], actionData[0x4e22]), objects, handles);
            var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false,
                movementAllowed: true, generatedFloorCaches: caches, capturedLevelTenFloor: true,
                generatedFloorNextHandle: arrival.GetProperty("nextHandle").GetUInt16());
            EpisodeTwoMoveResult managed = session.Move(action);
            byte[] expectedData = Convert.FromHexString(trace.GetProperty("resultDataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedRecords = ReadAllocations(trace.GetProperty("resultAllocations"));
            Dictionary<ushort, byte[]> expectedCaches = trace.GetProperty("resultGlobalAllocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            Dictionary<ushort, byte[]> actualRecords = session.World.Player.Items.ToDictionary(
                pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles) actualRecords[pair.Value] = session.World.MapObjects[pair.Key];
            string expectedMessage = string.Join("\n", trace.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()).Where(message => message is not null));
            int difference = FirstDifference(session.World.Player.Data, expectedData, 0x6000);
            bool recordsMatch = actualRecords.Count == expectedRecords.Count && expectedRecords.All(pair =>
                actualRecords.TryGetValue(pair.Key, out byte[]? record) && record.AsSpan().SequenceEqual(pair.Value));
            bool cachesMatch = session.GeneratedFloorCaches.Count == expectedCaches.Count && expectedCaches.All(pair =>
                session.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? cache) && cache.AsSpan().SequenceEqual(pair.Value));
            if (managed.Moved != (trace.GetProperty("nativeReturn").GetInt32() != 0) || difference >= 0 ||
                !recordsMatch || !cachesMatch || session.GeneratedFloorNextHandle != trace.GetProperty("nextHandle").GetUInt16() ||
                (managed.Message ?? "") != expectedMessage)
                throw new InvalidDataException($"C2 trapdoor-arrival level-ten action {action} differs from native: " +
                    $"moved={managed.Moved}, data=0x{difference:X4} " +
                    $"(managed={session.World.Player.Data[difference]:x2}, native={expectedData[difference]:x2}), " +
                    $"heap={recordsMatch}, caches={cachesMatch}, " +
                    $"message='{managed.Message}'/'{expectedMessage}'.");
            matched++;
        }
        if (matched != 8) throw new InvalidDataException("C2 trapdoor-arrival movement fixture did not replay all eight actions.");
        Console.WriteLine("PASS C2 trapdoor-generated level-ten first movement: all eight native actions match gameplay data, cache, RNG and complete logical heap.");
    }

    static void CheckCapturedLevelTenStep(NeImage image)
    {
        string fixturePath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-ten-movement-oracle.json.gz"));
        if (Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(fixturePath))) !=
            "4fdf49f21d46f549ab6e2cf1604e3e9ba684b0d7a3cf5c2998fb64faad65eab6")
            throw new InvalidDataException("C2 level-ten movement fixture bytes changed.");
        using var file = File.OpenRead(fixturePath);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        string transitionPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-seven-transition-episode-2.json.gz"));
        if (Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(transitionPath))) !=
            "4d8240ffd6720fbd5ffae3566fafb314b420c6eb014b9b7bd0011c0ac930c87c" ||
            image.Sha256 != SourceHash || root.GetProperty("sourceSha256").GetString() != SourceHash ||
            root.GetProperty("levelTenConstructorResultSha256").GetString() != "539c591110e4b08d92243eec9924c9b42ffdcef152ca3284cfc5ede4a6b390fa" ||
            root.GetProperty("resultSha256").GetString() != "19fb7e3751bac414ffdd909d2331db37b52a3d9dfb36aacb21f94ff775add684" ||
            root.GetProperty("secondResultSha256").GetString() != "edc24d02025de2e45b7b62cf583e96a6eb7d4b2cb68875f5caa01f81560843cb" ||
            root.GetProperty("thirdResultSha256").GetString() != "eac33c28c69778aa4ae1dd068198ad5e1db052709637c44fa76b08a27d48f621" ||
            root.GetProperty("fourthResultSha256").GetString() != "0f5990900a2a9017932fc9a66d09679d2379961ee8eb3fb11fdaefe748e156f5" ||
            root.GetProperty("traces").GetArrayLength() != 8 ||
            !root.GetProperty("traces").EnumerateArray().Select(trace => trace.GetProperty("action").GetUInt16())
                .SequenceEqual(Enumerable.Range(1, 8).Select(action => (ushort)action)))
            throw new InvalidDataException("C2 level-ten movement fixture source or native action differs.");

        byte[] sourceData = Convert.FromHexString(root.GetProperty("sourceDataSegment").GetString()!);
        Dictionary<ushort, byte[]> sourceRecords = ReadAllocations(root.GetProperty("sourceAllocations"));
        EpisodeTwoStartSession CreateSession()
        {
            byte[] data = sourceData.ToArray();
            Dictionary<ushort, byte[]> records = sourceRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            var objects = new Dictionary<byte, byte[]>();
            var handles = new Dictionary<byte, ushort>();
            for (int index = 1; index <= byte.MaxValue; index++)
            {
                ushort handle = ItemStore.Word(data, 0x4a66 + index * 2);
                if (handle == 0) continue;
                objects.Add((byte)index, records[handle]);
                handles.Add((byte)index, handle);
            }
            var world = new RecoveredEpisodeTwoStartWorld(
                new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4ef0), records),
                (short)ItemStore.Word(data, 0x0388), (short)ItemStore.Word(data, 0x038a),
                new(data[0x4e23], data[0x4e22]), objects, handles);
            return new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false,
                movementAllowed: true, capturedLevelTenFloor: true,
                generatedFloorNextHandle: root.GetProperty("sourceNextHandle").GetUInt16());
        }

        var changedSession = CreateSession();
        ItemStore.Put(changedSession.World.Player.Data, 0x38a, 63);
        byte[] changedData = changedSession.World.Player.Data.ToArray();
        string? changedStateRefusal = null;
        try { changedSession.Move(1); }
        catch (NotSupportedException error) { changedStateRefusal = error.Message; }
        if (changedStateRefusal != "C2 generated-floor movement is recovered only for 48, 56 and 64 tile levels." ||
            !changedSession.World.Player.Data.AsSpan().SequenceEqual(changedData))
            throw new InvalidDataException("C2 malformed level-ten dimensions did not refuse unchanged.");

        foreach (JsonElement trace in root.GetProperty("traces").EnumerateArray())
        {
            var session = CreateSession();
            ushort action = trace.GetProperty("action").GetUInt16();
            EpisodeTwoMoveResult managed = session.Move(action);
            byte[] nativeData = Convert.FromHexString(trace.GetProperty("resultDataSegment").GetString()!);
            Dictionary<ushort, byte[]> nativeRecords = ReadAllocations(trace.GetProperty("resultAllocations"));
            string nativeMessage = string.Join("\n", trace.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()).Where(message => message is not null));
            int difference = FirstDifference(session.World.Player.Data, nativeData, 0xD000);
            bool recordsMatch = session.World.Player.Items.Count == nativeRecords.Count && nativeRecords.All(pair =>
                session.World.Player.Items.TryGetValue(pair.Key, out byte[]? record) && record.AsSpan().SequenceEqual(pair.Value));
            bool nativeMoved = trace.GetProperty("nativeReturn").GetInt32() != 0;
            if (managed.Moved != nativeMoved || (managed.Message ?? "") != nativeMessage || difference >= 0 || !recordsMatch)
                throw new InvalidDataException($"C2 captured level-ten action {action} differs from native: moved={managed.Moved}/{nativeMoved}, message='{managed.Message}'/'{nativeMessage}', data difference=0x{difference:X4}, records match={recordsMatch}.");

        }
        JsonElement[] secondTraces = root.GetProperty("secondTraces").EnumerateArray().ToArray();
        if (secondTraces.Length != 64 || !secondTraces.Select(trace =>
                (trace.GetProperty("firstAction").GetUInt16(), trace.GetProperty("action").GetUInt16()))
            .SequenceEqual(Enumerable.Range(1, 8).SelectMany(first => Enumerable.Range(1, 8)
                .Select(action => ((ushort)first, (ushort)action)))))
            throw new InvalidDataException("C2 level-ten movement fixture does not cover all second directions.");
        foreach (JsonElement trace in secondTraces)
        {
            ushort firstAction = trace.GetProperty("firstAction").GetUInt16();
            var session = CreateSession();
            _ = session.Move(firstAction);
            byte[] source = Convert.FromHexString(trace.GetProperty("sourceDataSegment").GetString()!);
            if (!session.World.Player.Data.AsSpan(0, 0xD000).SequenceEqual(source.AsSpan(0, 0xD000)))
                throw new InvalidDataException($"C2 level-ten second-move source {firstAction}/{trace.GetProperty("action").GetUInt16()} differs from the native first result.");
            Dictionary<ushort, byte[]> sourceHeap = ReadAllocations(trace.GetProperty("sourceAllocations"));
            if (session.World.Player.Items.Count != sourceHeap.Count || sourceHeap.Any(pair =>
                    !session.World.Player.Items.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                throw new InvalidDataException("C2 level-ten second-move source heap differs from its native first result.");
            EpisodeTwoMoveResult managed = session.Move(trace.GetProperty("action").GetUInt16());
            byte[] expected = Convert.FromHexString(trace.GetProperty("resultDataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedHeap = ReadAllocations(trace.GetProperty("resultAllocations"));
            string expectedMessage = string.Join("\n", trace.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()).Where(message => message is not null));
            int difference = FirstDifference(session.World.Player.Data, expected, 0xD000);
            bool recordsMatch = session.World.Player.Items.Count == expectedHeap.Count && expectedHeap.All(pair =>
                session.World.Player.Items.TryGetValue(pair.Key, out byte[]? record) && record.AsSpan().SequenceEqual(pair.Value));
            if (managed.Moved != (trace.GetProperty("nativeReturn").GetInt32() != 0) ||
                (managed.Message ?? "") != expectedMessage || difference >= 0 || !recordsMatch ||
                session.GeneratedFloorNextHandle != trace.GetProperty("nextHandle").GetUInt16())
                throw new InvalidDataException($"C2 captured level-ten action {firstAction}/{trace.GetProperty("action").GetUInt16()} differs from native: moved={managed.Moved}/{trace.GetProperty("nativeReturn").GetInt32()}, message='{managed.Message}'/'{expectedMessage}', data=0x{difference:X4}, heap={recordsMatch}, next={session.GeneratedFloorNextHandle}/{trace.GetProperty("nextHandle").GetUInt16()}.");
        }
        JsonElement[] thirdTraces = root.GetProperty("thirdTraces").EnumerateArray().ToArray();
        if (thirdTraces.Length != 512 || !thirdTraces.Select(trace =>
                (trace.GetProperty("firstAction").GetUInt16(), trace.GetProperty("secondAction").GetUInt16(),
                    trace.GetProperty("action").GetUInt16()))
            .SequenceEqual(Enumerable.Range(1, 8).SelectMany(first => Enumerable.Range(1, 8)
                .SelectMany(second => Enumerable.Range(1, 8).Select(action =>
                    ((ushort)first, (ushort)second, (ushort)action))))))
            throw new InvalidDataException("C2 level-ten movement fixture does not cover all third directions.");
        int matchedThirdActions = 0, refusedThirdActions = 0;
        foreach (JsonElement trace in thirdTraces)
        {
            ushort firstAction = trace.GetProperty("firstAction").GetUInt16();
            ushort secondAction = trace.GetProperty("secondAction").GetUInt16();
            ushort thirdAction = trace.GetProperty("action").GetUInt16();
            var session = CreateSession();
            _ = session.Move(firstAction);
            _ = session.Move(secondAction);
            byte[] before = session.World.Player.Data.ToArray();
            Dictionary<ushort, byte[]> beforeHeap = session.World.Player.Items
                .ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            EpisodeTwoMoveResult managed;
            try { managed = session.Move(thirdAction); }
            catch (NotSupportedException error)
            {
                if (string.IsNullOrWhiteSpace(error.Message) || !session.World.Player.Data.AsSpan().SequenceEqual(before) ||
                    beforeHeap.Count != session.World.Player.Items.Count || beforeHeap.Any(pair =>
                        !session.World.Player.Items.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
                    throw new InvalidDataException($"C2 refused level-ten third action {firstAction}/{secondAction}/{thirdAction} with an empty reason or after mutation.", error);
                refusedThirdActions++;
                continue;
            }
            byte[] expected = Convert.FromHexString(trace.GetProperty("resultDataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedHeap = ReadAllocations(trace.GetProperty("resultAllocations"));
            string expectedMessage = string.Join("\n", trace.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()).Where(message => message is not null));
            int difference = FirstDifference(session.World.Player.Data, expected, 0xD000);
            bool recordsMatch = session.World.Player.Items.Count == expectedHeap.Count && expectedHeap.All(pair =>
                session.World.Player.Items.TryGetValue(pair.Key, out byte[]? record) && record.AsSpan().SequenceEqual(pair.Value));
            if (managed.Moved != (trace.GetProperty("nativeReturn").GetInt32() != 0) ||
                (managed.Message ?? "") != expectedMessage || difference >= 0 || !recordsMatch ||
                session.GeneratedFloorNextHandle != trace.GetProperty("nextHandle").GetUInt16())
                throw new InvalidDataException($"C2 captured level-ten action {firstAction}/{secondAction}/{thirdAction} differs from native: moved={managed.Moved}, data=0x{difference:X4}, heap={recordsMatch}.");
            if (firstAction == 3 && secondAction == 3 && thirdAction == 3)
            {
                JsonElement fourth = root.GetProperty("fourthCase");
                EpisodeTwoMoveResult fourthMove = session.Move(fourth.GetProperty("action").GetUInt16());
                byte[] fourthExpected = Convert.FromHexString(fourth.GetProperty("resultDataSegment").GetString()!);
                Dictionary<ushort, byte[]> fourthHeap = ReadAllocations(fourth.GetProperty("resultAllocations"));
                string fourthMessage = string.Join("\n", fourth.GetProperty("statusCalls").EnumerateArray()
                    .Select(call => call[1].GetString()).Where(message => message is not null));
                int fourthDifference = FirstDifference(session.World.Player.Data, fourthExpected, 0xD000);
                bool fourthRecordsMatch = session.World.Player.Items.Count == fourthHeap.Count && fourthHeap.All(pair =>
                    session.World.Player.Items.TryGetValue(pair.Key, out byte[]? record) && record.AsSpan().SequenceEqual(pair.Value));
                if (fourthMove.Moved != (fourth.GetProperty("nativeReturn").GetInt32() != 0) ||
                    (fourthMove.Message ?? "") != fourthMessage || fourthDifference >= 0 || !fourthRecordsMatch ||
                    session.GeneratedFloorNextHandle != fourth.GetProperty("nextHandle").GetUInt16())
                    throw new InvalidDataException($"C2 level-ten fourth action after 3/3/3 differs from native: data=0x{fourthDifference:X4}, heap={fourthRecordsMatch}.");
            }
            matchedThirdActions++;
        }
        if (matchedThirdActions + refusedThirdActions != thirdTraces.Length)
            throw new InvalidDataException("C2 level-ten third-action fixture outcomes were not all replayed or refused.");
        Console.WriteLine($"PASS C2 level-ten movement tree: {matchedThirdActions} native third actions matched; {refusedThirdActions} explicitly refused unchanged; the 3/3/3/3 continuation also matches.");
    }

    static void CheckCapturedLevelNineFirstMovement(NeImage image)
    {
        string fixturePath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-nine-first-movement-oracle.json.gz"));
        byte[] fixtureBytes = File.ReadAllBytes(fixturePath);
        if (Convert.ToHexStringLower(SHA256.HashData(fixtureBytes)) !=
            "e145828f973a0681acc9afe3e8f29924cc366e8ad00266b8102387af1676f3ed")
            throw new InvalidDataException("C2 level-nine first-movement fixture bytes changed.");
        using var file = File.OpenRead(fixturePath);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        string parentPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-seven-transition-episode-2.json.gz"));
        if (image.Sha256 != SourceHash || root.GetProperty("sourceSha256").GetString() != SourceHash ||
            Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(parentPath))) !=
            root.GetProperty("parentFixtureSha256").GetString() || root.GetProperty("traces").GetArrayLength() != 8 ||
            !root.GetProperty("traces").EnumerateArray().Select(trace => trace.GetProperty("action").GetUInt16())
                .SequenceEqual(Enumerable.Range(1, 8).Select(action => (ushort)action)))
            throw new InvalidDataException("C2 level-nine first-movement fixture identity or coverage changed.");

        byte[] sourceData = Convert.FromHexString(root.GetProperty("sourceDataSegment").GetString()!);
        Dictionary<ushort, byte[]> sourceRecords = ReadAllocations(root.GetProperty("sourceAllocations"));
        Dictionary<ushort, byte[]> sourceCaches = root.GetProperty("sourceGlobalAllocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        EpisodeTwoStartSession CreateSession()
        {
            byte[] data = sourceData.ToArray();
            Dictionary<ushort, byte[]> records = sourceRecords.ToDictionary(pair => pair.Key,
                pair => pair.Value.ToArray());
            var objects = new Dictionary<byte, byte[]>();
            var handles = new Dictionary<byte, ushort>();
            for (int index = 1; index <= byte.MaxValue; index++)
            {
                ushort handle = ItemStore.Word(data, 0x4a66 + index * 2);
                if (handle == 0) continue;
                objects.Add((byte)index, records[handle]);
                handles.Add((byte)index, handle);
            }
            var world = new RecoveredEpisodeTwoStartWorld(
                new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4ef0), records),
                (short)ItemStore.Word(data, 0x0388), (short)ItemStore.Word(data, 0x038a),
                new(data[0x4e23], data[0x4e22]), objects, handles, sourceCaches);
            return new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false,
                movementAllowed: true, capturedLevelNineFloor: true,
                generatedFloorNextHandle: root.GetProperty("sourceNextHandle").GetUInt16());
        }

        var changedSession = CreateSession();
        ItemStore.Put(changedSession.World.Player.Data, 0x4e02,
            (ushort)(ItemStore.Word(changedSession.World.Player.Data, 0x4e02) ^ 1));
        byte[] changedData = changedSession.World.Player.Data.ToArray();
        try
        {
            _ = changedSession.Move(3);
            throw new InvalidDataException("C2 altered level-nine entry unexpectedly passed its movement evidence gate.");
        }
        catch (NotSupportedException exception) when (exception.Message ==
            "C2 level-nine movement is recovered only from the captured descent state.")
        {
            if (!changedSession.World.Player.Data.AsSpan().SequenceEqual(changedData))
                throw new InvalidDataException("C2 altered level-nine movement refusal mutated the source state.");
        }

        foreach (JsonElement trace in root.GetProperty("traces").EnumerateArray())
        {
            EpisodeTwoStartSession session = CreateSession();
            ushort action = trace.GetProperty("action").GetUInt16();
            EpisodeTwoMoveResult result = session.Move(action);
            byte[] expectedData = Convert.FromHexString(trace.GetProperty("resultDataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedRecords = ReadAllocations(trace.GetProperty("resultAllocations"));
            Dictionary<ushort, byte[]> actualRecords = session.World.Player.Items
                .ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles)
                actualRecords[pair.Value] = session.World.MapObjects[pair.Key];
            Dictionary<ushort, byte[]> expectedCaches = trace.GetProperty("resultGlobalAllocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            string expectedMessage = string.Join("\n", trace.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()).Where(message => message is not null));
            bool dataMatches = session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000));
            bool recordsMatch = actualRecords.Count == expectedRecords.Count && expectedRecords.All(pair =>
                actualRecords.TryGetValue(pair.Key, out byte[]? actual) && actual.AsSpan().SequenceEqual(pair.Value));
            bool cachesMatch = session.GeneratedFloorCaches.Count == expectedCaches.Count && expectedCaches.All(pair =>
                session.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? actual) && actual.AsSpan().SequenceEqual(pair.Value));
            byte[] actualData = session.World.Player.Data;
            if (actualData[0x4e23] != expectedData[0x4e23] || actualData[0x4e22] != expectedData[0x4e22] ||
                !dataMatches || !recordsMatch || !cachesMatch ||
                session.GeneratedFloorNextHandle != trace.GetProperty("nextHandle").GetUInt16() ||
                result.Message != (expectedMessage.Length == 0 ? null : expectedMessage))
                throw new InvalidDataException($"C2 level-nine first action {action} differs from native gameplay data, heap, cache, allocator or message.");
        }
        Console.WriteLine("PASS C2 level-nine first movement: all eight first-action branches match native, including the hidden speed glyph and its due species-23 turn.");
    }

    static void CheckCapturedLevelNineFollowupMovement(NeImage image)
    {
        string fixturePath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-nine-followup-movement-oracle.json.gz"));
        byte[] fixtureBytes = File.ReadAllBytes(fixturePath);
        if (Convert.ToHexStringLower(SHA256.HashData(fixtureBytes)) !=
            "9909d26a4816c2170745c5bfc3033024e35cc92b3063b0b406ec01bc82b7c2f3")
            throw new InvalidDataException("C2 level-nine follow-up fixture bytes changed.");
        using var file = File.OpenRead(fixturePath);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        if (image.Sha256 != SourceHash || root.GetProperty("sourceSha256").GetString() != SourceHash ||
            root.GetProperty("parentFixtureSha256").GetString() !=
                Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(Path.GetFullPath(Path.Combine(
                    AppContext.BaseDirectory, "../../../..",
                    "CastleOfTheWinds/evidence/ghidra/episode-2-level-seven-transition-episode-2.json.gz"))))) ||
            root.GetProperty("secondAction4Traces").GetArrayLength() != 8)
            throw new InvalidDataException("C2 level-nine follow-up fixture identity or coverage changed.");

        byte[] sourceData = Convert.FromHexString(root.GetProperty("sourceDataSegment").GetString()!);
        Dictionary<ushort, byte[]> sourceRecords = ReadAllocations(root.GetProperty("sourceAllocations"));
        Dictionary<ushort, byte[]> sourceCaches = root.GetProperty("sourceGlobalAllocations").EnumerateArray()
            .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
        int matchedBranches = 0, refusedBranches = 0;
        foreach (JsonElement trace in root.GetProperty("secondAction4Traces").EnumerateArray())
        {
            byte[] data = sourceData.ToArray();
            Dictionary<ushort, byte[]> records = sourceRecords.ToDictionary(pair => pair.Key,
                pair => pair.Value.ToArray());
            var objects = new Dictionary<byte, byte[]>();
            var handles = new Dictionary<byte, ushort>();
            for (int index = 1; index <= byte.MaxValue; index++)
            {
                ushort handle = ItemStore.Word(data, 0x4a66 + index * 2);
                if (handle == 0) continue;
                objects.Add((byte)index, records[handle]);
                handles.Add((byte)index, handle);
            }
            var world = new RecoveredEpisodeTwoStartWorld(
                new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4ef0), records),
                (short)ItemStore.Word(data, 0x0388), (short)ItemStore.Word(data, 0x038a),
                new(data[0x4e23], data[0x4e22]), objects, handles, sourceCaches);
            var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false,
                movementAllowed: true, capturedLevelNineFloor: true,
                readLocalClock: () => new DateTime(2026, 10, 23, 10, 20, 30),
                generatedFloorNextHandle: root.GetProperty("sourceNextHandle").GetUInt16());
            EpisodeTwoMoveResult first = session.Move(4);
            ushort secondAction = trace.GetProperty("action").GetUInt16();
            if (secondAction == 2)
            {
                byte[] nativeTrapdoorData = Convert.FromHexString(trace.GetProperty("resultDataSegment").GetString()!);
                if (ItemStore.Word(nativeTrapdoorData, 0x0096) != 10 ||
                    trace.GetProperty("resultAllocations").GetArrayLength() != 107 || nativeTrapdoorData[0x0e12] != 1)
                    throw new InvalidDataException("C2 captured level-nine trapdoor fixture no longer records its native level-ten population and map state.");
            }
            byte[] beforeFollowupData = session.World.Player.Data.ToArray();
            Dictionary<ushort, byte[]> beforeFollowupRecords = session.World.Player.Items.ToDictionary(pair => pair.Key,
                pair => pair.Value.ToArray());
            Dictionary<ushort, byte[]> beforeFollowupCaches = session.GeneratedFloorCaches.ToDictionary(pair => pair.Key,
                pair => pair.Value.ToArray());
            EpisodeTwoMoveResult result;
            try { result = session.Move(secondAction); }
            catch (NotSupportedException exception) when (exception.Message ==
                "C2 generated-floor movement through objects, events or traps is not recovered.")
            {
                if (!session.World.Player.Data.AsSpan().SequenceEqual(beforeFollowupData) ||
                    session.World.Player.Items.Count != beforeFollowupRecords.Count || beforeFollowupRecords.Any(pair =>
                        !session.World.Player.Items.TryGetValue(pair.Key, out byte[]? actual) || !actual.AsSpan().SequenceEqual(pair.Value)) ||
                    session.GeneratedFloorCaches.Count != beforeFollowupCaches.Count || beforeFollowupCaches.Any(pair =>
                        !session.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? actual) || !actual.AsSpan().SequenceEqual(pair.Value)))
                    throw new InvalidDataException($"C2 level-nine action 4/{secondAction} refusal mutated the captured action-four state.", exception);
                refusedBranches++;
                continue;
            }
            byte[] expectedData = Convert.FromHexString(trace.GetProperty("resultDataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedRecords = ReadAllocations(trace.GetProperty("resultAllocations"));
            Dictionary<ushort, byte[]> actualRecords = session.World.Player.Items
                .ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles)
                actualRecords[pair.Value] = session.World.MapObjects[pair.Key];
            Dictionary<ushort, byte[]> expectedCaches = trace.GetProperty("resultGlobalAllocations").EnumerateArray()
                .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
                    item => Convert.FromHexString(item.GetProperty("hex").GetString()!));
            string expectedMessage = string.Join("\n", trace.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()).Where(message => message is not null));
            int difference = FirstDifference(session.World.Player.Data, expectedData, 0x6000);
            bool recordsMatch = actualRecords.Count == expectedRecords.Count && expectedRecords.All(pair =>
                actualRecords.TryGetValue(pair.Key, out byte[]? actual) && actual.AsSpan().SequenceEqual(pair.Value));
            bool cachesMatch = session.GeneratedFloorCaches.Count == expectedCaches.Count && expectedCaches.All(pair =>
                session.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? actual) && actual.AsSpan().SequenceEqual(pair.Value));
            if (!first.Moved || difference >= 0 || !recordsMatch || !cachesMatch ||
                session.GeneratedFloorNextHandle != trace.GetProperty("nextHandle").GetUInt16() ||
                result.Message != (expectedMessage.Length == 0 ? null : expectedMessage))
                throw new InvalidDataException($"C2 level-nine action 4/{secondAction} differs from native: firstMoved={first.Moved}, data=0x{difference:X4}, heap={recordsMatch}, caches={cachesMatch}, message='{result.Message}'/'{expectedMessage}'.");
            matchedBranches++;
        }
        if (matchedBranches + refusedBranches != 8 || refusedBranches != 0)
            throw new InvalidDataException("C2 level-nine follow-up movement did not replay all eight native second actions.");
        Console.WriteLine($"PASS C2 level-nine follow-up movement: all {matchedBranches} second actions after action four, including the trapdoor transition to level ten, match native.");
    }

    static void VerifySpeciesOneDefaultTurn(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-species-one-default-turn-oracle.json.gz"));
        byte[] fixtureBytes = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(fixtureBytes)) !=
            "f82ac28d6f9771dfe6ff31f1cf22ae1d1cff1a7b63c1fbe003a224ec8971e179")
            throw new InvalidDataException("C2 species-one default-turn fixture bytes changed.");
        using var file = File.OpenRead(path);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        if (image.Sha256 != SourceHash || root.GetProperty("sourceSha256").GetString() != SourceHash ||
            root.GetProperty("sourceFixtureSha256").GetString() !=
            "88da85f16713de64264430f43b3eb32ef168a776479fd64fd7bfbd5fa79aba25")
            throw new InvalidDataException("C2 species-one default-turn fixture targets changed native input.");
        foreach (JsonProperty slice in root.GetProperty("instructionSlices").EnumerateObject())
        {
            JsonElement value = slice.Value;
            byte[] code = image.Data(image.Segments[value.GetProperty("segmentIndex").GetInt32()]);
            int offset = value.GetProperty("offset").GetInt32(), length = value.GetProperty("length").GetInt32();
            if (!code.AsSpan(offset, length).SequenceEqual(Convert.FromHexString(value.GetProperty("bytes").GetString()!)) ||
                Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) != value.GetProperty("sha256").GetString())
                throw new InvalidDataException($"C2 species-one native {slice.Name} instruction slice changed.");
        }

        JsonElement input = root.GetProperty("input"), native = root.GetProperty("result");
        byte[] data = Convert.FromHexString(input.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> records = ReadAllocations(input.GetProperty("allocations"));
        ushort actorHandle = input.GetProperty("actorHandle").GetUInt16();
        if (ItemStore.Word(data, 0x0096) != 3 || ItemStore.Read32(data, 0x3d0a) != 0x65a ||
            actorHandle != 0x6102 || records[actorHandle][1] != 1 || ItemStore.Word(records[actorHandle], 10) != 0x0f ||
            ItemStore.Read32(records[actorHandle], 14) != 0x659 ||
            !root.GetProperty("handlerOffsets").EnumerateArray().Select(item => item.GetInt32())
                .SequenceEqual(new[] { 0x0ed4, 0x1142, 0x3612 }) ||
            !root.GetProperty("randomBounds").EnumerateArray().Select(item => item.GetInt32()).SequenceEqual(new[] { 8 }))
            throw new InvalidDataException("C2 species-one native default-turn input or branch trace changed.");

        var player = new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4ef0), records);
        var mapObjects = new Dictionary<byte, byte[]>();
        var objectHandles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(data, 0x4a66 + index * 2);
            if (handle != 0 && records.TryGetValue(handle, out byte[]? record))
            {
                objectHandles.Add((byte)index, handle);
                mapObjects.Add((byte)index, record);
            }
        }
        var world = new RecoveredEpisodeTwoStartWorld(player, (short)ItemStore.Word(data, 0x0388),
            (short)ItemStore.Word(data, 0x038a), new(data[0x4e23], data[0x4e22]), mapObjects, objectHandles);
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        var items = new ItemStore(world, image);
        var messages = new List<string>();
        if (!session.RunGeneratedDefaultActor(data, world, items, records[actorHandle],
                new(data[0x4e23], data[0x4e22]), ItemStore.Read32(data, 0x3d0a), messages))
            throw new InvalidDataException("C2 species-one native default turn was refused by the recovered handler.");
        byte[] nativeData = Convert.FromHexString(native.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> nativeRecords = ReadAllocations(native.GetProperty("allocations"));
        if (!data.AsSpan(0, 0xB000).SequenceEqual(nativeData.AsSpan(0, 0xB000)) || messages.Count != 0 ||
            items.Records.Count != nativeRecords.Count || nativeRecords.Any(pair =>
                !items.Records.TryGetValue(pair.Key, out byte[]? actual) || !actual.AsSpan().SequenceEqual(pair.Value)) ||
            items.NextHandle != native.GetProperty("nextHandle").GetUInt16())
            throw new InvalidDataException("C2 species-one native default wandering differs in gameplay data, heap or allocator state.");
        using var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        digest.AppendData(data.AsSpan(0, 0xB000));
        Span<byte> header = stackalloc byte[4];
        foreach (var pair in items.Records.OrderBy(pair => pair.Key))
        {
            BinaryPrimitives.WriteUInt16LittleEndian(header, pair.Key);
            BinaryPrimitives.WriteUInt16LittleEndian(header[2..], (ushort)pair.Value.Length);
            digest.AppendData(header);
            digest.AppendData(pair.Value);
        }
        if (Convert.ToHexStringLower(digest.GetHashAndReset()) != root.GetProperty("resultSha256").GetString())
            throw new InvalidDataException("C2 species-one native default-turn replay digest changed.");
    }

    static void VerifySpecies96Turns(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-species-96-dormant-turn-oracle.json.gz"));
        byte[] fixtureBytes = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(fixtureBytes)) !=
            "21aae6cbfe5cc797d55a6d7f0e998d17b80580929cf502c743290576fce9cd6a")
            throw new InvalidDataException("C2 species96 dormant-turn fixture bytes changed.");
        using var file = File.OpenRead(path);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        if (image.Sha256 != SourceHash || root.GetProperty("sourceSha256").GetString() != SourceHash ||
            root.GetProperty("sourceFixtureSha256").GetString() !=
            "8cba5a158bc200f2922ad8cce2f6d8c9d9933de91d8760f78c80675a1c4ec0d4")
            throw new InvalidDataException("C2 species96 dormant-turn fixture targets changed native input.");
        foreach (JsonProperty slice in root.GetProperty("instructionSlices").EnumerateObject())
        {
            JsonElement value = slice.Value;
            byte[] code = image.Data(image.Segments[value.GetProperty("segmentIndex").GetInt32()]);
            int offset = value.GetProperty("offset").GetInt32(), length = value.GetProperty("length").GetInt32();
            if (!code.AsSpan(offset, length).SequenceEqual(Convert.FromHexString(value.GetProperty("bytes").GetString()!)) ||
                Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) != value.GetProperty("sha256").GetString())
                throw new InvalidDataException($"C2 species96 native {slice.Name} instruction slice changed.");
        }

        JsonElement input = root.GetProperty("input"), native = root.GetProperty("result");
        byte[] data = Convert.FromHexString(input.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> records = ReadAllocations(input.GetProperty("allocations"));
        ushort actorHandle = input.GetProperty("actorHandle").GetUInt16();
        uint clock = ItemStore.Read32(data, 0x3d0a);
        if (ItemStore.Word(data, 0x0096) != 3 || clock != 0x65a || actorHandle != 0x60f2 ||
            records.Count != 143 || records[actorHandle][1] != 96 || ItemStore.Word(records[actorHandle], 10) != 0x0e ||
            ItemStore.Read32(records[actorHandle], 14) != 0x67b ||
            !root.GetProperty("handlerOffsets").EnumerateArray().Select(item => item.GetInt32())
                .SequenceEqual(new[] { 0x0ed4, 0x1964, 0x1142, 0x1364, 0x1371 }) ||
            root.GetProperty("randomBounds").GetArrayLength() != 0 || native.GetProperty("statusCalls").GetArrayLength() != 0)
            throw new InvalidDataException("C2 species96 native dormant-turn input or branch trace changed.");

        var player = new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4ef0), records);
        var world = new RecoveredEpisodeTwoStartWorld(player, (short)ItemStore.Word(data, 0x0388),
            (short)ItemStore.Word(data, 0x038a), new(data[0x4e23], data[0x4e22]),
            new Dictionary<byte, byte[]>(), new Dictionary<byte, ushort>());
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        if (!session.TryWakeGeneratedDefaultActor(data, records[actorHandle], clock))
            throw new InvalidDataException("C2 species96 native dormant default turn was not handled.");
        byte[] nativeData = Convert.FromHexString(native.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> nativeRecords = ReadAllocations(native.GetProperty("allocations"));
        if (!data.AsSpan(0, 0xB000).SequenceEqual(nativeData.AsSpan(0, 0xB000)) ||
            records.Count != nativeRecords.Count || nativeRecords.Any(pair =>
                !records.TryGetValue(pair.Key, out byte[]? actual) || !actual.AsSpan().SequenceEqual(pair.Value)) ||
            input.GetProperty("nextHandle").GetUInt16() != native.GetProperty("nextHandle").GetUInt16())
            throw new InvalidDataException("C2 species96 native dormant clock sync differs in gameplay data or heap state.");
        using var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        digest.AppendData(data.AsSpan(0, 0xB000));
        Span<byte> header = stackalloc byte[4];
        foreach (var pair in records.OrderBy(pair => pair.Key))
        {
            BinaryPrimitives.WriteUInt16LittleEndian(header, pair.Key);
            BinaryPrimitives.WriteUInt16LittleEndian(header[2..], (ushort)pair.Value.Length);
            digest.AppendData(header);
            digest.AppendData(pair.Value);
        }
        if (Convert.ToHexStringLower(digest.GetHashAndReset()) != root.GetProperty("resultSha256").GetString())
            throw new InvalidDataException("C2 species96 native dormant-turn replay digest changed.");

        JsonElement active = root.GetProperty("activeTurn"), activeInput = active.GetProperty("input"),
            activeNative = active.GetProperty("result");
        byte[] activeData = Convert.FromHexString(activeInput.GetProperty("dataSegment").GetString()!);
        byte[] activeActor = Convert.FromHexString(activeInput.GetProperty("actor").GetString()!);
        Dictionary<ushort, byte[]> activeRecords = ReadAllocations(input.GetProperty("allocations"));
        activeRecords[actorHandle] = activeActor;
        var mapObjects = new Dictionary<byte, byte[]>();
        var objectHandles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort objectHandle = ItemStore.Word(activeData, 0x4a66 + index * 2);
            if (objectHandle != 0 && activeRecords.TryGetValue(objectHandle, out byte[]? record))
            {
                mapObjects.Add((byte)index, record);
                objectHandles.Add((byte)index, objectHandle);
            }
        }
        var activePlayer = new RecoveredEpisodeTwoNewPlayer(activeData, ItemStore.Word(activeData, 0x4ef0), activeRecords);
        var activeWorld = new RecoveredEpisodeTwoStartWorld(activePlayer,
            (short)ItemStore.Word(activeData, 0x0388), (short)ItemStore.Word(activeData, 0x038a),
            new(activeData[0x4e23], activeData[0x4e22]), mapObjects, objectHandles);
        var activeSession = new EpisodeTwoStartSession(image, activeWorld, importedPartOne: false, showPartOneStory: false);
        var activeItems = new ItemStore(activeWorld, image);
        var activeMessages = new List<string>();
        if (!activeSession.RunGeneratedFloorActors(activeData, activeWorld, activeItems, [activeActor],
                new(activeData[0x4e23], activeData[0x4e22]), activeMessages, out _) || activeMessages.Count != 0)
            throw new InvalidDataException("C2 species96 active/due default turn was not handled without presentation.");
        byte[] activeNativeData = Convert.FromHexString(activeNative.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> activeNativeRecords = ReadAllocations(activeNative.GetProperty("allocations"));
        if (!activeData.AsSpan(0, 0xb000).SequenceEqual(activeNativeData.AsSpan(0, 0xb000)) ||
            activeItems.Records.Count != activeNativeRecords.Count || activeNativeRecords.Any(pair =>
                !activeItems.Records.TryGetValue(pair.Key, out byte[]? actual) || !actual.AsSpan().SequenceEqual(pair.Value)) ||
            activeItems.NextHandle != activeNative.GetProperty("nextHandle").GetUInt16() ||
            !active.GetProperty("handlerOffsets").EnumerateArray().Select(item => item.GetInt32())
                .SequenceEqual(new[] { 0x0ed4, 0x1964, 0x1142, 0x1371 }) ||
            !active.GetProperty("randomBounds").EnumerateArray().Select(item => item.GetInt32()).SequenceEqual([8]))
            throw new InvalidDataException("C2 species96 active default wandering differs in data, heap, RNG or native dispatch trace.");
        using var activeDigest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        activeDigest.AppendData(activeData.AsSpan(0, 0xb000));
        foreach (var pair in activeItems.Records.OrderBy(pair => pair.Key))
        {
            BinaryPrimitives.WriteUInt16LittleEndian(header, pair.Key);
            BinaryPrimitives.WriteUInt16LittleEndian(header[2..], (ushort)pair.Value.Length);
            activeDigest.AppendData(header);
            activeDigest.AppendData(pair.Value);
        }
        if (Convert.ToHexStringLower(activeDigest.GetHashAndReset()) != active.GetProperty("resultSha256").GetString())
            throw new InvalidDataException("C2 species96 active-turn replay digest changed.");

        JsonElement attack = root.GetProperty("adjacentAttack"), attackInput = attack.GetProperty("input"),
            attackNative = attack.GetProperty("result");
        byte[] attackData = Convert.FromHexString(attackInput.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> attackRecords = ReadAllocations(input.GetProperty("allocations"));
        ushort attackHandle = attackInput.GetProperty("actorHandle").GetUInt16();
        attackRecords[attackHandle] = Convert.FromHexString(attackInput.GetProperty("actor").GetString()!);
        var attackObjects = new Dictionary<byte, byte[]>();
        var attackObjectHandles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort objectHandle = ItemStore.Word(attackData, 0x4a66 + index * 2);
            if (objectHandle != 0 && attackRecords.TryGetValue(objectHandle, out byte[]? record))
            {
                attackObjects.Add((byte)index, record);
                attackObjectHandles.Add((byte)index, objectHandle);
            }
        }
        var attackPlayer = new RecoveredEpisodeTwoNewPlayer(attackData, ItemStore.Word(attackData, 0x4ef0), attackRecords);
        var attackWorld = new RecoveredEpisodeTwoStartWorld(attackPlayer,
            (short)ItemStore.Word(attackData, 0x0388), (short)ItemStore.Word(attackData, 0x038a),
            new(attackData[0x4e23], attackData[0x4e22]), attackObjects, attackObjectHandles);
        var attackSession = new EpisodeTwoStartSession(image, attackWorld, importedPartOne: false, showPartOneStory: false);
        var attackItems = new ItemStore(attackWorld, image);
        var attackMessages = new List<string>();
        byte[] attackNativeData = Convert.FromHexString(attackNative.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> attackNativeRecords = ReadAllocations(attackNative.GetProperty("allocations"));
        if (!attackSession.RunGeneratedFloorActors(attackData, attackWorld, attackItems, [attackRecords[attackHandle]],
                new(attackData[0x4e23], attackData[0x4e22]), attackMessages, out _) ||
            !attackMessages.SequenceEqual(["The Giant Bat bites you!"]) ||
            !attackData.AsSpan(0, 0xb000).SequenceEqual(attackNativeData.AsSpan(0, 0xb000)) ||
            attackItems.Records.Count != attackNativeRecords.Count || attackNativeRecords.Any(pair =>
                !attackItems.Records.TryGetValue(pair.Key, out byte[]? actual) || !actual.AsSpan().SequenceEqual(pair.Value)) ||
            attackItems.NextHandle != attackNative.GetProperty("nextHandle").GetUInt16() ||
            !attack.GetProperty("handlerOffsets").EnumerateArray().Select(item => item.GetInt32())
                .SequenceEqual(new[] { 0x0ed4, 0x1964, 0x1142, 0x1371 }) ||
            !attack.GetProperty("randomBounds").EnumerateArray().Select(item => item.GetInt32()).SequenceEqual([2, 100, 2]) ||
            attackNative.GetProperty("statusCalls").GetArrayLength() != 1 ||
            attackNative.GetProperty("statusCalls")[0][0].GetInt32() != 1 ||
            attackNative.GetProperty("statusCalls")[0][1].GetString() != "The Giant Bat bites you!")
            throw new InvalidDataException("C2 species96 adjacent attack differs in data, heap, RNG, message or native dispatch trace.");
        using var attackDigest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        attackDigest.AppendData(attackData.AsSpan(0, 0xb000));
        foreach (var pair in attackItems.Records.OrderBy(pair => pair.Key))
        {
            BinaryPrimitives.WriteUInt16LittleEndian(header, pair.Key);
            BinaryPrimitives.WriteUInt16LittleEndian(header[2..], (ushort)pair.Value.Length);
            attackDigest.AppendData(header);
            attackDigest.AppendData(pair.Value);
        }
        if (Convert.ToHexStringLower(attackDigest.GetHashAndReset()) != attack.GetProperty("resultSha256").GetString())
            throw new InvalidDataException("C2 species96 adjacent-attack replay digest changed.");

        JsonElement special = root.GetProperty("adjacentSpecial"), specialInput = special.GetProperty("input"),
            specialNative = special.GetProperty("result");
        byte[] specialData = Convert.FromHexString(specialInput.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> specialRecords = ReadAllocations(input.GetProperty("allocations"));
        ushort specialHandle = specialInput.GetProperty("actorHandle").GetUInt16();
        specialRecords[specialHandle] = Convert.FromHexString(specialInput.GetProperty("actor").GetString()!);
        var specialObjects = new Dictionary<byte, byte[]>();
        var specialObjectHandles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort objectHandle = ItemStore.Word(specialData, 0x4a66 + index * 2);
            if (objectHandle != 0 && specialRecords.TryGetValue(objectHandle, out byte[]? record))
            {
                specialObjects.Add((byte)index, record);
                specialObjectHandles.Add((byte)index, objectHandle);
            }
        }
        var specialPlayer = new RecoveredEpisodeTwoNewPlayer(specialData, ItemStore.Word(specialData, 0x4ef0), specialRecords);
        var specialWorld = new RecoveredEpisodeTwoStartWorld(specialPlayer,
            (short)ItemStore.Word(specialData, 0x0388), (short)ItemStore.Word(specialData, 0x038a),
            new(specialData[0x4e23], specialData[0x4e22]), specialObjects, specialObjectHandles);
        var specialSession = new EpisodeTwoStartSession(image, specialWorld, importedPartOne: false, showPartOneStory: false);
        var specialItems = new ItemStore(specialWorld, image);
        var specialMessages = new List<string>();
        if (!specialSession.RunGeneratedFloorActors(specialData, specialWorld, specialItems, [specialRecords[specialHandle]],
                new(specialData[0x4e23], specialData[0x4e22]), specialMessages, out _) || specialMessages.Count != 0)
            throw new InvalidDataException("C2 species96 blocked flee attempt did not complete without presentation.");
        byte[] specialNativeData = Convert.FromHexString(specialNative.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> specialNativeRecords = ReadAllocations(specialNative.GetProperty("allocations"));
        if (!specialData.AsSpan(0, 0xb000).SequenceEqual(specialNativeData.AsSpan(0, 0xb000)) ||
            specialItems.Records.Count != specialNativeRecords.Count || specialNativeRecords.Any(pair =>
                !specialItems.Records.TryGetValue(pair.Key, out byte[]? actual) || !actual.AsSpan().SequenceEqual(pair.Value)) ||
            specialItems.NextHandle != specialNative.GetProperty("nextHandle").GetUInt16() ||
            !special.GetProperty("handlerOffsets").EnumerateArray().Select(item => item.GetInt32())
                .SequenceEqual(new[] { 0x0ed4, 0x1964 }) ||
            !special.GetProperty("randomBounds").EnumerateArray().Select(item => item.GetInt32()).SequenceEqual([2, 8, 8, 8]) ||
            !special.GetProperty("helperCalls").EnumerateArray().Select(item =>
                (item[0].GetInt32(), item[1].GetInt32())).SequenceEqual(new[]
                {
                    (15, 0x3672), (8, 0x11ac), (15, 0x3cda), (8, 0x11ac),
                    (15, 0x3cda), (8, 0x11ac), (15, 0x3cda)
                }) ||
            specialNative.GetProperty("statusCalls").GetArrayLength() != 0)
            throw new InvalidDataException("C2 species96 blocked flee attempt differs in data, heap, RNG or native dispatch trace.");
        using var specialDigest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        specialDigest.AppendData(specialData.AsSpan(0, 0xb000));
        foreach (var pair in specialItems.Records.OrderBy(pair => pair.Key))
        {
            BinaryPrimitives.WriteUInt16LittleEndian(header, pair.Key);
            BinaryPrimitives.WriteUInt16LittleEndian(header[2..], (ushort)pair.Value.Length);
            specialDigest.AppendData(header);
            specialDigest.AppendData(pair.Value);
        }
        if (Convert.ToHexStringLower(specialDigest.GetHashAndReset()) != special.GetProperty("resultSha256").GetString())
            throw new InvalidDataException("C2 species96 blocked-flee replay digest changed.");

        JsonElement flee = root.GetProperty("adjacentFlee"), fleeInput = flee.GetProperty("input"),
            fleeNative = flee.GetProperty("result");
        byte[] fleeData = Convert.FromHexString(fleeInput.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> fleeRecords = ReadAllocations(input.GetProperty("allocations"));
        ushort fleeHandle = fleeInput.GetProperty("actorHandle").GetUInt16();
        fleeRecords[fleeHandle] = Convert.FromHexString(fleeInput.GetProperty("actor").GetString()!);
        var fleeObjects = new Dictionary<byte, byte[]>();
        var fleeObjectHandles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort objectHandle = ItemStore.Word(fleeData, 0x4a66 + index * 2);
            if (objectHandle != 0 && fleeRecords.TryGetValue(objectHandle, out byte[]? record))
            {
                fleeObjects.Add((byte)index, record);
                fleeObjectHandles.Add((byte)index, objectHandle);
            }
        }
        var fleePlayer = new RecoveredEpisodeTwoNewPlayer(fleeData, ItemStore.Word(fleeData, 0x4ef0), fleeRecords);
        var fleeWorld = new RecoveredEpisodeTwoStartWorld(fleePlayer,
            (short)ItemStore.Word(fleeData, 0x0388), (short)ItemStore.Word(fleeData, 0x038a),
            new(fleeData[0x4e23], fleeData[0x4e22]), fleeObjects, fleeObjectHandles);
        var fleeSession = new EpisodeTwoStartSession(image, fleeWorld, importedPartOne: false, showPartOneStory: false);
        var fleeItems = new ItemStore(fleeWorld, image);
        var fleeMessages = new List<string>();
        if (!fleeSession.RunGeneratedFloorActors(fleeData, fleeWorld, fleeItems, [fleeRecords[fleeHandle]],
                new(fleeData[0x4e23], fleeData[0x4e22]), fleeMessages, out _) || fleeMessages.Count != 0)
            throw new InvalidDataException("C2 species96 adjacent flee relocation did not complete without presentation.");
        byte[] fleeNativeData = Convert.FromHexString(fleeNative.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> fleeNativeRecords = ReadAllocations(fleeNative.GetProperty("allocations"));
        if (!fleeData.AsSpan(0, 0xb000).SequenceEqual(fleeNativeData.AsSpan(0, 0xb000)) ||
            fleeItems.Records.Count != fleeNativeRecords.Count || fleeNativeRecords.Any(pair =>
                !fleeItems.Records.TryGetValue(pair.Key, out byte[]? actual) || !actual.AsSpan().SequenceEqual(pair.Value)) ||
            fleeItems.NextHandle != fleeNative.GetProperty("nextHandle").GetUInt16() ||
            !flee.GetProperty("handlerOffsets").EnumerateArray().Select(item => item.GetInt32())
                .SequenceEqual(new[] { 0x0ed4, 0x1964 }) ||
            !flee.GetProperty("randomBounds").EnumerateArray().Select(item => item.GetInt32()).SequenceEqual([2, 8]) ||
            !flee.GetProperty("helperCalls").EnumerateArray().Select(item =>
                (item[0].GetInt32(), item[1].GetInt32())).SequenceEqual(new[]
                {
                    (15, 0x3672), (8, 0x11ac), (15, 0x3cda), (15, 0x3abe)
                }) || fleeNative.GetProperty("statusCalls").GetArrayLength() != 0)
            throw new InvalidDataException("C2 species96 adjacent flee differs in data, heap, RNG or native helper trace.");
        using var fleeDigest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        fleeDigest.AppendData(fleeData.AsSpan(0, 0xb000));
        foreach (var pair in fleeItems.Records.OrderBy(pair => pair.Key))
        {
            BinaryPrimitives.WriteUInt16LittleEndian(header, pair.Key);
            BinaryPrimitives.WriteUInt16LittleEndian(header[2..], (ushort)pair.Value.Length);
            fleeDigest.AppendData(header);
            fleeDigest.AppendData(pair.Value);
        }
        if (Convert.ToHexStringLower(fleeDigest.GetHashAndReset()) != flee.GetProperty("resultSha256").GetString())
            throw new InvalidDataException("C2 species96 adjacent-flee replay digest changed.");

        JsonElement contentsFlee = root.GetProperty("adjacentFleeOntoContents"),
            contentsInput = contentsFlee.GetProperty("input"), contentsNative = contentsFlee.GetProperty("result");
        byte[] contentsData = Convert.FromHexString(contentsInput.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> contentsRecords = ReadAllocations(input.GetProperty("allocations"));
        ushort contentsActorHandle = contentsInput.GetProperty("actorHandle").GetUInt16();
        contentsRecords[contentsActorHandle] = Convert.FromHexString(contentsInput.GetProperty("actor").GetString()!);
        var contentsObjects = new Dictionary<byte, byte[]>();
        var contentsObjectHandles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort objectHandle = ItemStore.Word(contentsData, 0x4a66 + index * 2);
            if (objectHandle == 0) continue;
            contentsObjects.Add((byte)index, contentsRecords[objectHandle]);
            contentsObjectHandles.Add((byte)index, objectHandle);
        }
        var contentsPlayer = new RecoveredEpisodeTwoNewPlayer(contentsData,
            ItemStore.Word(contentsData, 0x4ef0), contentsRecords);
        var contentsWorld = new RecoveredEpisodeTwoStartWorld(contentsPlayer,
            (short)ItemStore.Word(contentsData, 0x0388), (short)ItemStore.Word(contentsData, 0x038a),
            new(contentsData[0x4e23], contentsData[0x4e22]), contentsObjects, contentsObjectHandles);
        var contentsSession = new EpisodeTwoStartSession(image, contentsWorld, importedPartOne: false,
            showPartOneStory: false);
        var contentsItems = new ItemStore(contentsWorld, image);
        var contentsMessages = new List<string>();
        if (!contentsSession.RunGeneratedFloorActors(contentsData, contentsWorld, contentsItems,
                [contentsRecords[contentsActorHandle]], new(contentsData[0x4e23], contentsData[0x4e22]),
                contentsMessages, out _) || contentsMessages.Count != 0)
            throw new InvalidDataException("C2 species96 flee onto a floor-list object did not complete without presentation.");
        byte[] contentsNativeData = Convert.FromHexString(contentsNative.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> contentsNativeRecords = ReadAllocations(contentsNative.GetProperty("allocations"));
        if (!contentsData.AsSpan(0, 0xb000).SequenceEqual(contentsNativeData.AsSpan(0, 0xb000)) ||
            contentsItems.Records.Count != contentsNativeRecords.Count || contentsNativeRecords.Any(pair =>
                !contentsItems.Records.TryGetValue(pair.Key, out byte[]? actual) || !actual.AsSpan().SequenceEqual(pair.Value)) ||
            contentsItems.NextHandle != contentsNative.GetProperty("nextHandle").GetUInt16() ||
            contentsRecords[contentsActorHandle][23] != 1 || contentsRecords[contentsActorHandle][22] != 7 ||
            ItemStore.Word(contentsObjects[19], 0) != ItemStore.Word(contentsRecords[contentsActorHandle], 28) ||
            !contentsFlee.GetProperty("randomBounds").EnumerateArray().Select(item => item.GetInt32()).SequenceEqual([2, 8]) ||
            contentsNative.GetProperty("statusCalls").GetArrayLength() != 0)
            throw new InvalidDataException("C2 species96 floor-list flee differs in data, heap, allocator or destination ownership.");
        using var contentsDigest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        contentsDigest.AppendData(contentsData.AsSpan(0, 0xb000));
        foreach (var pair in contentsItems.Records.OrderBy(pair => pair.Key))
        {
            BinaryPrimitives.WriteUInt16LittleEndian(header, pair.Key);
            BinaryPrimitives.WriteUInt16LittleEndian(header[2..], (ushort)pair.Value.Length);
            contentsDigest.AppendData(header);
            contentsDigest.AppendData(pair.Value);
        }
        if (Convert.ToHexStringLower(contentsDigest.GetHashAndReset()) != contentsFlee.GetProperty("resultSha256").GetString())
            throw new InvalidDataException("C2 species96 floor-list flee replay digest changed.");
    }

    static void CompareGeneratedTeleportTrap(NeImage image, JsonElement trace)
    {
        byte[] sourceData = Convert.FromHexString(trace.GetProperty("sourceDataSegment").GetString()!);
        Dictionary<ushort, byte[]> sourceRecords = ReadAllocations(trace.GetProperty("sourceAllocations"));
        var objects = new Dictionary<byte, byte[]>();
        var handles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(sourceData, 0x4a66 + index * 2);
            if (handle == 0) continue;
            objects.Add((byte)index, sourceRecords[handle]);
            handles.Add((byte)index, handle);
        }
        ushort player = ItemStore.Word(sourceData, 0x4ef0);
        var world = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(sourceData, player, sourceRecords),
            (short)ItemStore.Word(sourceData, 0x0388), (short)ItemStore.Word(sourceData, 0x038a),
            new(sourceData[0x4e23], sourceData[0x4e22]), objects, handles);
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        EpisodeTwoMoveResult move = session.Move(trace.GetProperty("action").GetUInt16());
        byte[] nativeData = Convert.FromHexString(trace.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> nativeRecords = ReadAllocations(trace.GetProperty("allocations"));
        string nativeMessage = string.Join("\n", trace.GetProperty("statusCalls").EnumerateArray()
            .Select(call => call[1].GetString()).Where(message => message is not null));
        bool recordsMatch = session.World.Player.Items.Count == nativeRecords.Count && nativeRecords.All(pair =>
            session.World.Player.Items.TryGetValue(pair.Key, out byte[]? current) &&
            (current.AsSpan().SequenceEqual(pair.Value) || IsViewBuffer(sourceData, pair.Key)));
        int difference = FirstDifference(session.World.Player.Data, nativeData, 0x8000);
        if (trace.GetProperty("trapKind").GetByte() != 3 ||
            trace.GetProperty("nativeReturn").GetInt32() != 1 ||
            !move.Moved || move.Message != nativeMessage || nativeMessage != "You trigger a teleport trap!" ||
            difference >= 0 || !recordsMatch ||
            ItemStore.Word(nativeRecords[checked((ushort)trace.GetProperty("trap")[3].GetInt32())], 4) != 0x0083 ||
            move.State.X != nativeData[0x4e23] || move.State.Y != nativeData[0x4e22])
            throw new InvalidDataException($"C2 generated-floor teleport trap differs at 0x{difference:X4}: message='{move.Message}'/'{nativeMessage}', destination={move.State.X},{move.State.Y}/{nativeData[0x4e23]},{nativeData[0x4e22]}, recordsMatch={recordsMatch}.");
    }

    static void CompareGeneratedTrap(NeImage image, JsonElement trace,
        (byte Kind, bool Hidden, byte Dexterity, short Resistance, short Health, short ResultHealth, uint Random,
            byte Phase, string? DeathReason, ushort DeathSubject, byte Terrain, byte Flags, byte TrapState, string Message) expected)
    {
        byte[] sourceData = Convert.FromHexString(trace.GetProperty("sourceDataSegment").GetString()!);
        Dictionary<ushort, byte[]> sourceRecords = ReadAllocations(trace.GetProperty("sourceAllocations"));
        var objects = new Dictionary<byte, byte[]>();
        var handles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(sourceData, 0x4a66 + index * 2);
            if (handle == 0) continue;
            objects.Add((byte)index, sourceRecords[handle]);
            handles.Add((byte)index, handle);
        }
        var world = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(sourceData, ItemStore.Word(sourceData, 0x4ef0), sourceRecords),
            (short)ItemStore.Word(sourceData, 0x0388), (short)ItemStore.Word(sourceData, 0x038a),
            new(sourceData[0x4e23], sourceData[0x4e22]), objects, handles);
        DateTime nativeClock = new(2026, 10, 23, 10, 20, 30);
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false,
            movementAllowed: true, readLocalClock: () => nativeClock,
            startupTimeZone: StartupClockRules.CompiledDefault);
        EpisodeTwoMoveResult move = session.Move(trace.GetProperty("action").GetUInt16());
        byte[] nativeData = Convert.FromHexString(trace.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> nativeRecords = ReadAllocations(trace.GetProperty("allocations"));
        string nativeMessage = string.Join("\n", trace.GetProperty("statusCalls").EnumerateArray()
            .Select(call => call[1].GetString()).Where(message => message is not null));
        string nativeDeathReason = Encoding.Latin1.GetString(nativeData.AsSpan(0x4e94, 80)).Split('\0')[0];
        string managedDeathReason = Encoding.Latin1.GetString(session.World.Player.Data.AsSpan(0x4e94, 80)).Split('\0')[0];
        ushort[] trap = trace.GetProperty("trap").EnumerateArray().Select(value => value.GetUInt16()).ToArray();
        int cell = 0x0cf2 + (trap[1] * 64 + trap[0]) * 3;
        int dataDifference = FirstDifference(session.World.Player.Data, nativeData, 0x8000);
        // shortcut: redraw scratch handle 0x6040 has no recovered owner; upgrade when its native allocator path is traced.
        bool hasPresentationScratchDelta = sourceRecords.TryGetValue(0x6040, out byte[]? presentationScratch) &&
            nativeRecords.TryGetValue(0x6040, out byte[]? nativeScratch) &&
            !presentationScratch.AsSpan().SequenceEqual(nativeScratch);
        bool presentationScratchIsolated = !hasPresentationScratchDelta ||
            !handles.Values.Contains((ushort)0x6040) && presentationScratch!.Length == 8 &&
            session.World.Player.Items.TryGetValue(0x6040, out byte[]? retainedScratch) &&
            retainedScratch.AsSpan().SequenceEqual(presentationScratch);
        bool recordsMatch = presentationScratchIsolated && session.World.Player.Items.Count == nativeRecords.Count &&
            nativeRecords.All(pair => session.World.Player.Items.TryGetValue(pair.Key, out byte[]? current) &&
                (pair.Key == 0x6040 && hasPresentationScratchDelta ? current.AsSpan().SequenceEqual(presentationScratch) :
                    current.AsSpan().SequenceEqual(pair.Value) || IsViewBuffer(sourceData, pair.Key)));
        JsonElement[] damageCalls = trace.GetProperty("attackCalls").EnumerateArray().ToArray();
        if (!move.Moved || move.Message != nativeMessage ||
            dataDifference >= 0 || nativeData[cell] != expected.Terrain || nativeData[cell + 1] != expected.Flags ||
            nativeData[cell + 2] != (expected.Kind == 18 ? 0 : trap[2]) || nativeRecords[trap[3]][4] != expected.TrapState ||
            trace.GetProperty("trapKind").GetByte() != expected.Kind ||
            trace.GetProperty("hidden").GetBoolean() != expected.Hidden ||
            expected.Kind == 4 && trace.GetProperty("carriedWeight").GetUInt32() != (expected.ResultHealth == 97 ? 5000u : 1500u) ||
            trace.GetProperty("dexterity").GetByte() != expected.Dexterity ||
            (expected.Kind == 8 ? trace.GetProperty("fireResistance").GetInt16() : expected.Kind == 10 ? trace.GetProperty("impactResistance").GetInt16() : trace.GetProperty("resistance").GetInt16()) != expected.Resistance ||
            trace.GetProperty("health").GetInt16() != expected.Health ||
            damageCalls.Length != 0 && damageCalls.Single().GetProperty("deathSubject").GetUInt16() != expected.DeathSubject ||
            move.Message != expected.Message || unchecked((short)ItemStore.Word(nativeData, 0x4e02)) != expected.ResultHealth ||
            session.World.Player.Data[0x4fce] != expected.Phase || nativeData[0x4fce] != expected.Phase ||
            nativeDeathReason != (expected.DeathReason ?? "") || managedDeathReason != (expected.DeathReason ?? "") ||
            ItemStore.Read32(nativeData, 0x4fca) != expected.Random || !recordsMatch ||
            trace.GetProperty("isolatedScheduler").GetProperty("actorCount").GetInt32() == 0 &&
                ItemStore.Word(sourceRecords[ItemStore.Word(sourceData, 0x4fd2)], 0) != 0)
            throw new InvalidDataException($"C2 generated-floor trap kind {expected.Kind} differs: moved={move.Moved}, message='{move.Message}'/'{nativeMessage}', dataDifference=0x{dataDifference:X4}, random=0x{ItemStore.Read32(nativeData, 0x4fca):X8}, recordsMatch={recordsMatch}.");

        byte[] guardedData = sourceData.ToArray();
        Dictionary<ushort, byte[]> guardedRecords = sourceRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        var guardedObjects = new Dictionary<byte, byte[]>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(guardedData, 0x4a66 + index * 2);
            if (handle != 0) guardedObjects.Add((byte)index, guardedRecords[handle]);
        }
        guardedRecords[trap[3]][4] = 23;
        var guardedWorld = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(guardedData, ItemStore.Word(guardedData, 0x4ef0), guardedRecords),
            (short)ItemStore.Word(guardedData, 0x0388), (short)ItemStore.Word(guardedData, 0x038a),
            new(guardedData[0x4e23], guardedData[0x4e22]), guardedObjects, handles);
        var guardedSession = new EpisodeTwoStartSession(image, guardedWorld, importedPartOne: false, showPartOneStory: false);
        byte[] guardedBefore = guardedData.ToArray();
        string? refusal = null;
        try { guardedSession.Move(trace.GetProperty("action").GetUInt16()); }
        catch (NotSupportedException error) { refusal = error.Message; }
        if (refusal != "This C2 generated-floor event or trap type is not recovered." ||
            !guardedData.AsSpan().SequenceEqual(guardedBefore) ||
            guardedRecords[trap[3]][4] != 23)
            throw new InvalidDataException("Unsupported C2 generated-floor trap did not refuse before mutation.");
    }

    static void CompareGeneratedKind12Actorful(NeImage image, JsonElement trace, ushort expectedLevel,
        int expectedActors, int expectedHandlerCalls)
    {
        byte[] sourceData = Convert.FromHexString(trace.GetProperty("sourceDataSegment").GetString()!);
        Dictionary<ushort, byte[]> sourceRecords = ReadAllocations(trace.GetProperty("sourceAllocations"));
        var objects = new Dictionary<byte, byte[]>();
        var handles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(sourceData, 0x4a66 + index * 2);
            if (handle == 0) continue;
            objects.Add((byte)index, sourceRecords[handle]);
            handles.Add((byte)index, handle);
        }
        Dictionary<ushort, byte[]> caches = trace.GetProperty("sourceGlobalAllocations").EnumerateArray()
            .ToDictionary(block => block.GetProperty("handle").GetUInt16(),
                block => Convert.FromHexString(block.GetProperty("hex").GetString()!));
        var world = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(sourceData, ItemStore.Word(sourceData, 0x4ef0), sourceRecords),
            (short)ItemStore.Word(sourceData, 0x0388), (short)ItemStore.Word(sourceData, 0x038a),
            new(sourceData[0x4e23], sourceData[0x4e22]), objects, handles, caches);
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false,
            movementAllowed: true, readLocalClock: () => new DateTime(2026, 10, 23, 10, 20, 30),
            startupTimeZone: StartupClockRules.CompiledDefault,
            generatedFloorNextHandle: trace.GetProperty("sourceNextHandle").GetUInt16());
        EpisodeTwoMoveResult move = session.Move(trace.GetProperty("action").GetUInt16());
        byte[] nativeData = Convert.FromHexString(trace.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> nativeRecords = ReadAllocations(trace.GetProperty("allocations"));
        string nativeMessage = string.Join("\n", trace.GetProperty("statusCalls").EnumerateArray()
            .Select(call => call[1].GetString()).Where(message => message is not null));
        Dictionary<ushort, byte[]> nativeCaches = trace.GetProperty("globalAllocations").EnumerateArray()
            .ToDictionary(block => block.GetProperty("handle").GetUInt16(),
                block => Convert.FromHexString(block.GetProperty("hex").GetString()!));
        bool hasRedrawScratch = sourceRecords.TryGetValue(0x6040, out byte[]? redrawScratch);
        bool redrawScratchMatch = !hasRedrawScratch || redrawScratch!.Length == 8 &&
            nativeRecords.TryGetValue(0x6040, out byte[]? nativeScratch) && nativeScratch.Length == 8;
        bool recordsMatch = redrawScratchMatch &&
            session.World.Player.Items.Count == nativeRecords.Count && nativeRecords.All(pair =>
                session.World.Player.Items.TryGetValue(pair.Key, out byte[]? actual) &&
                (hasRedrawScratch && pair.Key == 0x6040
                    ? actual.AsSpan().SequenceEqual(redrawScratch)
                    : actual.AsSpan().SequenceEqual(pair.Value)));
        bool cachesMatch = session.GeneratedFloorCaches.Count == nativeCaches.Count && nativeCaches.All(pair =>
            session.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? actual) && actual.AsSpan().SequenceEqual(pair.Value));
        int difference = FirstDifference(session.World.Player.Data.AsSpan(0, 0x6000), nativeData.AsSpan(0, 0x6000), 0x6000);
        if (trace.GetProperty("trapKind").GetByte() != 12 || trace.GetProperty("level").GetUInt16() != expectedLevel ||
            trace.GetProperty("isolatedScheduler").GetProperty("actorCount").GetInt32() != expectedActors ||
            trace.GetProperty("handlerCalls").GetArrayLength() != expectedHandlerCalls || !move.Moved || move.Message != nativeMessage ||
            nativeMessage != "A cloud of gas surrounds you!\nYou fall asleep!" || difference >= 0 || !recordsMatch || !cachesMatch ||
            ItemStore.Word(nativeData, 0x023a) != 0x39 || ItemStore.Word(nativeData, 0x023c) != 600 ||
            ItemStore.Read32(session.World.Player.Data, 0x4fca) != ItemStore.Read32(nativeData, 0x4fca))
            throw new InvalidDataException($"C2 level-{expectedLevel} actorful sleep-gas movement differs from native: message='{move.Message}'/'{nativeMessage}', data=0x{difference:X4}, recordsMatch={recordsMatch}, cachesMatch={cachesMatch}.");
        Console.WriteLine($"PASS C2 level-{expectedLevel} actorful sleep-gas movement preserves the native queued wait and all {expectedActors} actor turns.");
    }

    static void CompareGeneratedFallingTrapdoor(NeImage image, JsonElement trace)
    {
        byte[] data = Convert.FromHexString(trace.GetProperty("sourceDataSegment").GetString()!);
        Dictionary<ushort, byte[]> records = ReadAllocations(trace.GetProperty("sourceAllocations"));
        ushort[] trap = trace.GetProperty("trap").EnumerateArray().Select(value => value.GetUInt16()).ToArray();
        ushort scheduler = ItemStore.Word(data, 0x4fd2);
        ushort trapHandle = ItemStore.Word(data, 0x4a66 + trap[2] * 2);
        string nativeMessage = string.Join("\n", trace.GetProperty("statusCalls").EnumerateArray()
            .Select(call => call[1].GetString()).Where(message => message is not null));
        Dictionary<ushort, byte[]> beforeTurn = ReadAllocations(trace.GetProperty("nativePreActorTurn").GetProperty("allocations"));
        Dictionary<ushort, byte[]> afterTurn = ReadAllocations(trace.GetProperty("allocations"));
        bool wakeTurnsMatch = new ushort[] { 0x60de, 0x60e4 }.All(handle =>
            beforeTurn.TryGetValue(handle, out byte[]? before) && before[10] == 0x0e &&
            afterTurn.TryGetValue(handle, out byte[]? after) && after[10] == 0x0f &&
            trace.GetProperty("handlerCalls").EnumerateArray().Any(call => call.GetProperty("mode").GetInt32() == 1 &&
                call.GetProperty("handle").GetUInt16() == handle));
        if (trace.GetProperty("trapKind").GetByte() != 22 || trap[0] != 10 || trap[1] != 44 ||
            ItemStore.Word(records[scheduler], 0) != 8 || (records[trapHandle][4] & 0x7f) != 22 ||
            trace.GetProperty("destinationLevel").GetUInt16() != 4 ||
            trace.GetProperty("handlerCalls").GetArrayLength() != 42 ||
            trace.GetProperty("nativeGeneratorInput").ValueKind != JsonValueKind.Object ||
            trace.GetProperty("nativeGeneratorOutput").ValueKind != JsonValueKind.Object ||
            trace.GetProperty("nativePreActorTurn").ValueKind != JsonValueKind.Object || !wakeTurnsMatch ||
            nativeMessage != "You fall through a trap door!")
            throw new InvalidDataException("C2 natural actorful kind-22 trapdoor fixture provenance changed.");
        var objects = new Dictionary<byte, byte[]>();
        var handles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(data, 0x4a66 + index * 2);
            if (handle == 0) continue;
            objects.Add((byte)index, records[handle]);
            handles.Add((byte)index, handle);
        }
        Dictionary<ushort, byte[]> caches = trace.GetProperty("sourceGlobalAllocations").EnumerateArray()
            .ToDictionary(block => block.GetProperty("handle").GetUInt16(),
                block => Convert.FromHexString(block.GetProperty("hex").GetString()!));
        var world = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4ef0), records),
            (short)ItemStore.Word(data, 0x0388), (short)ItemStore.Word(data, 0x038a),
            new(data[0x4e23], data[0x4e22]), objects, handles, caches);
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false,
            movementAllowed: true, readLocalClock: () => new DateTime(2026, 10, 23, 10, 20, 30, 400),
            startupTimeZone: StartupClockRules.CompiledDefault,
            generatedFloorNextHandle: trace.GetProperty("sourceNextHandle").GetUInt16());
        EpisodeTwoMoveResult result = session.Move(trace.GetProperty("action").GetUInt16());
        byte[] nativeData = Convert.FromHexString(trace.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> nativeRecords = ReadAllocations(trace.GetProperty("allocations"));
        bool recordsMatch = session.World.Player.Items.Count == nativeRecords.Count && nativeRecords.All(pair =>
            session.World.Player.Items.TryGetValue(pair.Key, out byte[]? actual) && actual.AsSpan().SequenceEqual(pair.Value));
        Dictionary<ushort, byte[]> nativeCaches = trace.GetProperty("globalAllocations").EnumerateArray()
            .ToDictionary(block => block.GetProperty("handle").GetUInt16(),
                block => Convert.FromHexString(block.GetProperty("hex").GetString()!));
        bool cachesMatch = session.GeneratedFloorCaches.Count == nativeCaches.Count && nativeCaches.All(pair =>
            session.GeneratedFloorCaches.TryGetValue(pair.Key, out byte[]? actual) && actual.AsSpan().SequenceEqual(pair.Value));
        int dataDifference = FirstDifference(session.World.Player.Data.AsSpan(0, 0x6000), nativeData.AsSpan(0, 0x6000), 0x6000);
        if (!result.Moved || result.Message != nativeMessage || dataDifference >= 0 || !recordsMatch || !cachesMatch ||
            session.GeneratedFloorNextHandle != trace.GetProperty("nextHandle").GetUInt16() ||
            session.World.Player.Data[0x4e23] != 15 || session.World.Player.Data[0x4e22] != 51)
            throw new InvalidDataException($"C2 natural kind-22 trapdoor differs from native: data=0x{dataDifference:X4}, records={recordsMatch}, caches={cachesMatch}, landing=({session.World.Player.Data[0x4e23]},{session.World.Player.Data[0x4e22]}), allocator={session.GeneratedFloorNextHandle:X4}/{trace.GetProperty("nextHandle").GetUInt16():X4}.");
    }

    static void RequireGeneratedTrapRefusal(NeImage image, JsonElement trace, byte kind)
    {
        byte[] data = Convert.FromHexString(trace.GetProperty("sourceDataSegment").GetString()!);
        Dictionary<ushort, byte[]> records = ReadAllocations(trace.GetProperty("sourceAllocations"));
        var objects = new Dictionary<byte, byte[]>();
        var handles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(data, 0x4a66 + index * 2);
            if (handle == 0) continue;
            objects.Add((byte)index, records[handle]);
            handles.Add((byte)index, handle);
        }
        var world = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4ef0), records),
            (short)ItemStore.Word(data, 0x0388), (short)ItemStore.Word(data, 0x038a),
            new(data[0x4e23], data[0x4e22]), objects, handles);
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        byte[] before = data.ToArray();
        Dictionary<ushort, byte[]> beforeRecords = records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        string? refusal = null;
        try { session.Move(trace.GetProperty("action").GetUInt16()); }
        catch (NotSupportedException error) { refusal = error.Message; }
        if (trace.GetProperty("trapKind").GetByte() != kind || refusal !=
                "This C2 generated-floor event or trap type is not recovered." ||
            !data.AsSpan().SequenceEqual(before) || records.Any(pair =>
                !beforeRecords.TryGetValue(pair.Key, out byte[]? old) || !pair.Value.AsSpan().SequenceEqual(old)))
            throw new InvalidDataException($"C2 generated-floor trap kind {kind} did not refuse atomically.");
    }

    static void CompareGeneratedPoisonGas(NeImage image, JsonElement trace)
    {
        byte[] sourceData = Convert.FromHexString(trace.GetProperty("sourceDataSegment").GetString()!);
        Dictionary<ushort, byte[]> sourceRecords = ReadAllocations(trace.GetProperty("sourceAllocations"));
        var objects = new Dictionary<byte, byte[]>();
        var handles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(sourceData, 0x4a66 + index * 2);
            if (handle == 0) continue;
            objects.Add((byte)index, sourceRecords[handle]);
            handles.Add((byte)index, handle);
        }
        var world = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(sourceData, ItemStore.Word(sourceData, 0x4ef0), sourceRecords),
            (short)ItemStore.Word(sourceData, 0x0388), (short)ItemStore.Word(sourceData, 0x038a),
            new(sourceData[0x4e23], sourceData[0x4e22]), objects, handles);
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false,
            movementAllowed: true, readLocalClock: () => new DateTime(2026, 10, 23, 10, 20, 30),
            startupTimeZone: StartupClockRules.CompiledDefault,
            generatedFloorNextHandle: trace.GetProperty("sourceNextHandle").GetUInt16());
        EpisodeTwoMoveResult move = session.Move(trace.GetProperty("action").GetUInt16());
        byte[] nativeData = Convert.FromHexString(trace.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> nativeRecords = ReadAllocations(trace.GetProperty("allocations"));
        string nativeMessage = string.Join("\n", trace.GetProperty("statusCalls").EnumerateArray()
            .Select(call => call[1].GetString()).Where(message => message is not null));
        ushort[] trap = trace.GetProperty("trap").EnumerateArray().Select(value => value.GetUInt16()).ToArray();
        ushort effectHandle = ItemStore.Word(nativeData, 0x040c);
        byte[] effect = nativeRecords[effectHandle];
        // shortcut: handle 0x6040 redraw state is captured but not emulated; revisit when its native allocation owner is recovered.
        byte[] presentationScratch = sourceRecords[0x6040];
        bool presentationScratchIsolated = !handles.Values.Contains((ushort)0x6040) &&
            presentationScratch.Length == 8 && !presentationScratch.AsSpan().SequenceEqual(nativeRecords[0x6040]) &&
            session.World.Player.Items.TryGetValue(0x6040, out byte[]? retainedScratch) &&
            retainedScratch.AsSpan().SequenceEqual(presentationScratch);
        bool recordsMatch = presentationScratchIsolated && session.World.Player.Items.Count == nativeRecords.Count &&
            nativeRecords.All(pair => session.World.Player.Items.TryGetValue(pair.Key, out byte[]? actual) &&
                (pair.Key == 0x6040 ? actual.AsSpan().SequenceEqual(presentationScratch) : actual.AsSpan().SequenceEqual(pair.Value)));
        string[] nativeUiCalls = trace.GetProperty("userCalls").EnumerateArray()
            .Select(call => call.GetProperty("name").GetString()!).ToArray();
        int cell = 0x0cf2 + (trap[1] * 64 + trap[0]) * 3;
        int difference = FirstDifference(session.World.Player.Data, nativeData, 0x6000);
        ushort level = ItemStore.Word(sourceData, 0x0096);
        ushort duration = unchecked((ushort)(ItemStore.Word(sourceData, 0x3d98 + level * 36) * 3));
        if (trace.GetProperty("trapKind").GetByte() != 13 || trace.GetProperty("level").GetUInt16() != level ||
            trace.GetProperty("nativeReturn").GetInt32() != 1 || !move.Moved || move.Message != nativeMessage ||
            nativeMessage != "A cloud of gas surrounds you!" || difference >= 0 || !recordsMatch ||
            !nativeUiCalls.Contains("SETRECT") || !nativeUiCalls.Contains("INVALIDATERECT") ||
            !nativeUiCalls.Contains("UPDATEWINDOW") ||
            effectHandle == 0 || ItemStore.Word(effect, 0) != 1 || ItemStore.Word(effect, 2) != 1 ||
            ItemStore.Word(effect, 4) != duration || ItemStore.Word(effect, 6) != TimedDamageQueue.Damage32 ||
            ItemStore.Word(effect, 8) != 1 || ItemStore.Word(session.World.Player.Data, 0x040c) != effectHandle ||
            nativeData[cell] != 0x22 || (nativeData[cell + 1] & 1) == 0 || nativeData[cell + 2] != trap[2] ||
            (nativeRecords[trap[3]][4] & 0x80) == 0 ||
            ItemStore.Read32(session.World.Player.Data, 0x4fca) != ItemStore.Read32(nativeData, 0x4fca))
            throw new InvalidDataException($"C2 generated level-{level} poison-gas dispatch differs from native: message='{move.Message}'/'{nativeMessage}', data=0x{difference:X4}, recordsMatch={recordsMatch}.");
    }

    static void CompareNaturalGeneratedTrap(NeImage image, JsonElement trace, byte kind)
    {
        byte[] sourceData = Convert.FromHexString(trace.GetProperty("sourceDataSegment").GetString()!);
        Dictionary<ushort, byte[]> sourceRecords = ReadAllocations(trace.GetProperty("sourceAllocations"));
        var objects = new Dictionary<byte, byte[]>();
        var handles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(sourceData, 0x4a66 + index * 2);
            if (handle == 0) continue;
            objects.Add((byte)index, sourceRecords[handle]);
            handles.Add((byte)index, handle);
        }
        var world = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(sourceData, ItemStore.Word(sourceData, 0x4ef0), sourceRecords),
            (short)ItemStore.Word(sourceData, 0x0388), (short)ItemStore.Word(sourceData, 0x038a),
            new(sourceData[0x4e23], sourceData[0x4e22]), objects, handles);
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false,
            movementAllowed: true, readLocalClock: () => new DateTime(2026, 10, 23, 10, 20, 30),
            startupTimeZone: StartupClockRules.CompiledDefault,
            generatedFloorNextHandle: trace.GetProperty("sourceNextHandle").GetUInt16());
        EpisodeTwoMoveResult move = session.Move(trace.GetProperty("action").GetUInt16());
        byte[] nativeData = Convert.FromHexString(trace.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> nativeRecords = ReadAllocations(trace.GetProperty("allocations"));
        string nativeMessage = string.Join("\n", trace.GetProperty("statusCalls").EnumerateArray()
            .Select(call => call[1].GetString()).Where(message => message is not null));
        ushort[] trap = trace.GetProperty("trap").EnumerateArray().Select(value => value.GetUInt16()).ToArray();
        // shortcut: handle 0x6040 redraw state is captured but not emulated; revisit when its native allocation owner is recovered.
        byte[] scratch = sourceRecords[0x6040];
        bool recordsMatch = sourceRecords.ContainsKey(0x6040) && scratch.Length == 8 &&
            !scratch.AsSpan().SequenceEqual(nativeRecords[0x6040]) &&
            session.World.Player.Items.Count == nativeRecords.Count &&
            nativeRecords.All(pair => session.World.Player.Items.TryGetValue(pair.Key, out byte[]? actual) &&
                (pair.Key == 0x6040 ? actual.AsSpan().SequenceEqual(scratch) : actual.AsSpan().SequenceEqual(pair.Value)));
        string[] nativeUiCalls = trace.GetProperty("userCalls").EnumerateArray()
            .Select(call => call.GetProperty("name").GetString()!).ToArray();
        int difference = FirstDifference(session.World.Player.Data, nativeData, 0x6000);
        bool freeTrapRecord = nativeRecords.TryGetValue(trap[3], out byte[]? trapRecord) &&
            trapRecord.Length == 8 && trapRecord.AsSpan().IndexOfAnyExcept((byte)0) < 0;
        if (trace.GetProperty("trapKind").GetByte() != kind ||
            trace.GetProperty("level").GetUInt16() != ItemStore.Word(sourceData, 0x0096) || !move.Moved || move.Message != nativeMessage ||
            difference >= 0 || !recordsMatch || !nativeUiCalls.Contains("SETRECT") ||
            !nativeUiCalls.Contains("INVALIDATERECT") || !nativeUiCalls.Contains("UPDATEWINDOW") ||
            !handles.TryGetValue((byte)trap[2], out ushort trapHandle) || trapHandle != trap[3] || !freeTrapRecord ||
            ItemStore.Word(nativeData, 0x4a66 + trap[2] * 2) != 0 ||
            session.World.MapObjects.ContainsKey((byte)trap[2]) || session.World.ObjectHandles.ContainsKey((byte)trap[2]) ||
            ItemStore.Read32(session.World.Player.Data, 0x4fca) != ItemStore.Read32(nativeData, 0x4fca))
            throw new InvalidDataException($"C2 naturally generated level-three trap kind {kind} differs from native: message='{move.Message}'/'{nativeMessage}', data=0x{difference:X4} managed=0x{(difference >= 0 ? session.World.Player.Data[difference] : 0):X2} native=0x{(difference >= 0 ? nativeData[difference] : 0):X2}, recordsMatch={recordsMatch}.");
    }

    static void CompareGeneratedGlyph(NeImage image, JsonElement trace)
    {
        byte[] sourceData = Convert.FromHexString(trace.GetProperty("sourceDataSegment").GetString()!);
        Dictionary<ushort, byte[]> sourceRecords = ReadAllocations(trace.GetProperty("sourceAllocations"));
        var objects = new Dictionary<byte, byte[]>();
        var handles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(sourceData, 0x4a66 + index * 2);
            if (handle == 0) continue;
            objects.Add((byte)index, sourceRecords[handle]);
            handles.Add((byte)index, handle);
        }
        ushort player = ItemStore.Word(sourceData, 0x4ef0);
        var world = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(sourceData, player, sourceRecords),
            (short)ItemStore.Word(sourceData, 0x0388), (short)ItemStore.Word(sourceData, 0x038a),
            new(sourceData[0x4e23], sourceData[0x4e22]), objects, handles);
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        EpisodeTwoMoveResult move = session.Move(trace.GetProperty("action").GetUInt16());
        byte[] nativeData = Convert.FromHexString(trace.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> nativeRecords = ReadAllocations(trace.GetProperty("allocations"));
        string nativeMessage = string.Join("\n", trace.GetProperty("statusCalls").EnumerateArray()
            .Select(call => call[1].GetString()).Where(message => message is not null));
        ushort[] trap = trace.GetProperty("trap").EnumerateArray().Select(value => value.GetUInt16()).ToArray();
        int cell = 0x0cf2 + (trap[1] * 64 + trap[0]) * 3;
        int difference = FirstDifference(session.World.Player.Data, nativeData, 0x6000);
        bool recordsMatch = session.World.Player.Items.Count == nativeRecords.Count && nativeRecords.All(pair =>
            session.World.Player.Items.TryGetValue(pair.Key, out byte[]? current) &&
            (current.AsSpan().SequenceEqual(pair.Value) || IsViewBuffer(sourceData, pair.Key)));
        if (trace.GetProperty("trapKind").GetByte() != 21 || trace.GetProperty("nativeReturn").GetInt32() != 0 ||
            !move.Moved || move.Message != nativeMessage || difference >= 0 || !recordsMatch ||
            nativeData[cell] != 0x25 || nativeData[cell + 1] != 2 || nativeData[cell + 2] != trap[2] ||
            nativeRecords[trap[3]][4] != 0x80 || trace.GetProperty("randomCalls").GetArrayLength() != 2 ||
            trace.GetProperty("randomCalls")[0].GetProperty("bound").GetInt32() != 4 ||
            trace.GetProperty("randomCalls")[1].GetProperty("bound").GetInt32() != 10 ||
            ItemStore.Read32(session.World.Player.Data, 0x4fca) != ItemStore.Read32(nativeData, 0x4fca))
            throw new InvalidDataException($"C2 generated-floor glyph differs at 0x{difference:X4}: message='{move.Message}'/'{nativeMessage}', recordsMatch={recordsMatch}.");
    }

    static void CompareGeneratedTrapdoor(NeImage image, JsonElement trace, uint seed, ushort destinationLevel)
    {
        if (destinationLevel == 5)
        {
            JsonElement[] dispatches = trace.GetProperty("transitionDispatches").EnumerateArray().ToArray();
            byte[] roster = [35, 83, 19, 12, 53, 3, 31, 47, 106];
            if (dispatches.Length != 17 || dispatches.Any(item => item.GetProperty("level").GetUInt16() != 5) ||
                !dispatches.Take(8).Select((item, index) => item.GetProperty("mode").GetByte() == 0 &&
                    item.GetProperty("clock").GetUInt32() == 1 &&
                    item.GetProperty("actors").EnumerateArray().Select(actor => actor.GetProperty("species").GetByte())
                        .SequenceEqual(roster.Take(index + 1))).All(match => match) ||
                !dispatches.Skip(8).Select((item, index) => item.GetProperty("mode").GetByte() == 1 &&
                    item.GetProperty("clock").GetUInt32() == 26 &&
                    item.GetProperty("currentSpecies").GetByte() == roster[index] &&
                    item.GetProperty("actors").EnumerateArray().Select(actor => actor.GetProperty("species").GetByte())
                        .SequenceEqual(roster)).All(match => match) ||
                dispatches[^1].GetProperty("random").GetUInt32() != 0xa930d9d3)
                throw new InvalidDataException("C2 level-five trapdoor native dispatch roster or RNG sequence changed.");
        }
        byte[] sourceData = Convert.FromHexString(trace.GetProperty("sourceDataSegment").GetString()!);
        byte[] nativeData = Convert.FromHexString(trace.GetProperty("dataSegment").GetString()!);
        ushort sourceGlobalHandle = trace.GetProperty("sourceNextGlobalHandle").GetUInt16();
        Dictionary<ushort, byte[]> sourceRecords = ReadAllocations(trace.GetProperty("sourceAllocations"));
        Dictionary<ushort, byte[]> nativeRecords = ReadAllocations(trace.GetProperty("allocations"));
        if (trace.GetProperty("sourceNextHandle").GetUInt16() != sourceRecords.Keys.Max() + 2 ||
            trace.GetProperty("nextHandle").GetUInt16() != nativeRecords.Keys.Max() + 2)
            throw new InvalidDataException("C2 kind-eleven trapdoor trace does not retain its native local-heap high-water handles.");
        if (trace.GetProperty("nextGlobalHandle").GetUInt16() != sourceGlobalHandle + 2 ||
            ItemStore.Word(nativeData, 0x0cd6) != sourceGlobalHandle ||
            trace.GetProperty("globalAllocations").GetArrayLength() !=
                trace.GetProperty("sourceGlobalAllocations").GetArrayLength() + 1)
            throw new InvalidDataException("C2 kind-eleven trapdoor trace did not restore and advance the native global allocator.");
        if (trace.GetProperty("trapKind").GetByte() != 11 || trace.GetProperty("seed").GetUInt32() != seed ||
            ItemStore.Word(sourceData, 0x0096) != 3 || ItemStore.Word(nativeData, 0x0096) != destinationLevel ||
            trace.GetProperty("destinationLevel").GetUInt16() != destinationLevel)
            throw new InvalidDataException("C2 kind-eleven trapdoor fixture does not capture the requested level-three drop.");
        var objects = new Dictionary<byte, byte[]>();
        var handles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(sourceData, 0x4a66 + index * 2);
            if (handle == 0) continue;
            objects.Add((byte)index, sourceRecords[handle]);
            handles.Add((byte)index, handle);
        }
        if (destinationLevel == 5)
            CompareGeneratedTrapdoorLevelFiveGenerator(image, trace, sourceData, sourceRecords, objects, handles);
        var world = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(sourceData, ItemStore.Word(sourceData, 0x4ef0), sourceRecords),
            (short)ItemStore.Word(sourceData, 0x0388), (short)ItemStore.Word(sourceData, 0x038a),
            new(sourceData[0x4e23], sourceData[0x4e22]), objects, handles);
        byte[] cacheData = sourceData.ToArray();
        Dictionary<ushort, byte[]> cacheRecords = sourceRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        Dictionary<byte, byte[]> cacheObjects = objects.ToDictionary(pair => pair.Key, pair => cacheRecords[handles[pair.Key]]);
        var cacheWorld = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(cacheData, ItemStore.Word(cacheData, 0x4ef0), cacheRecords),
            (short)ItemStore.Word(cacheData, 0x0388), (short)ItemStore.Word(cacheData, 0x038a),
            new(cacheData[0x4e23], cacheData[0x4e22]), cacheObjects,
            handles.ToDictionary(pair => pair.Key, pair => pair.Value));
        byte[] terrain = image.Data(image.Segments[17]);
        byte[] appearances = Enumerable.Range(0, 256).Select(tile => terrain[0xf6 + tile * 4]).ToArray();
        byte[] revealMarkers = Enumerable.Range(0, 256).Select(tile => terrain[0xf5 + tile * 4]).ToArray();
        byte[] categories = Enumerable.Range(0, 256).Select(tile => terrain[0xf7 + tile * 4]).ToArray();
        var cacheItems = new ItemStore(cacheWorld, image);
        var trap = trace.GetProperty("trap").EnumerateArray().Select(value => value.GetInt16()).ToArray();
        if (!EpisodeTwoPlayerMovementRules.MoveGeneratedDungeonFloorStep(cacheData, appearances, revealMarkers,
                trace.GetProperty("action").GetUInt16(), allowSpikeTrap: true, advanceCalendar: false))
            throw new InvalidDataException("C2 kind-eleven trapdoor cache replay did not enter the trap tile.");
        _ = EpisodeTwoDungeonTrapActions.TriggerRandomTrapdoor(image, cacheData, cacheObjects, handles,
            cacheItems, new(trap[0], trap[1]));
        cacheWorld = cacheWorld with
        {
            Player = cacheWorld.Player with { Items = cacheItems.Records.ToDictionary(pair => pair.Key, pair => pair.Value) }
        };
        ushort cacheHandle = trace.GetProperty("sourceNextGlobalHandle").GetUInt16();
        byte[] encodedCache = EpisodeTwoLevelCacheRecovery.Save(cacheWorld, cacheHandle);
        JsonElement nativeCache = trace.GetProperty("globalAllocations").EnumerateArray().Single(block =>
            block.GetProperty("handle").GetUInt16() == cacheHandle);
        byte[] nativeCacheBytes = Convert.FromHexString(nativeCache.GetProperty("hex").GetString()!);
        if (!encodedCache.AsSpan().SequenceEqual(nativeCacheBytes) ||
            !cacheData.AsSpan(0x0cd2, 6).SequenceEqual(nativeData.AsSpan(0x0cd2, 6)) ||
            ItemStore.Word(cacheData, 0x3d9c + ItemStore.Word(cacheData, 0x0096) * 36) != cacheHandle)
            throw new InvalidDataException("C2 kind-eleven trapdoor source cache bytes or GlobalAlloc metadata differ from native.");
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false,
            movementAllowed: true, readLocalClock: () => new DateTime(2026, 10, 23, 10, 20, 30, 400),
            startupTimeZone: StartupClockRules.CompiledDefault);
        EpisodeTwoMoveResult move = session.Move(trace.GetProperty("action").GetUInt16());
        string nativeMessage = string.Join("\n", trace.GetProperty("statusCalls").EnumerateArray()
            .Select(call => call[1].GetString()).Where(message => message is not null));
        Dictionary<ushort, byte[]> managedRecords = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach (var pair in session.World.ObjectHandles)
            managedRecords.TryAdd(pair.Value, session.World.MapObjects[pair.Key]);
        bool recordsMatch = managedRecords.Count == nativeRecords.Count && nativeRecords.All(pair =>
            managedRecords.TryGetValue(pair.Key, out byte[]? actual) && actual.AsSpan().SequenceEqual(pair.Value));
        int difference = FirstDifference(session.World.Player.Data, nativeData, 0x6000);
        if (!move.Moved || move.Message != nativeMessage || nativeMessage != "You fall through a trap door!" ||
            ItemStore.Word(session.World.Player.Data, 0x0096) != destinationLevel || difference >= 0 || !recordsMatch)
        {
            string recordDiffs = string.Join(";", nativeRecords.Where(pair =>
                    !managedRecords.TryGetValue(pair.Key, out byte[]? actual) || !actual.AsSpan().SequenceEqual(pair.Value))
                .Select(pair =>
                {
                    if (!managedRecords.TryGetValue(pair.Key, out byte[]? actual)) return $"{pair.Key:X4}:missing";
                    if (actual.Length != pair.Value.Length) return $"{pair.Key:X4}:length{actual.Length}/{pair.Value.Length}";
                    int offset = FirstDifference(actual, pair.Value, actual.Length);
                    return $"{pair.Key:X4}+{offset:X2}:{actual[offset]:X2}/{pair.Value[offset]:X2}";
                }));
            throw new InvalidDataException($"C2 generated-floor kind-eleven transition differs from native: level={ItemStore.Word(session.World.Player.Data, 0x0096)}, message='{move.Message}'/'{nativeMessage}', dataDifference=0x{difference:X4}, recordsMatch={recordsMatch}, recordDiffs={recordDiffs}.");
        }
        if (trace.GetProperty("followup").ValueKind == JsonValueKind.Object)
        {
            JsonElement followup = trace.GetProperty("followup");
            EpisodeTwoMoveResult moved;
            try { moved = session.Move(followup.GetProperty("action").GetUInt16()); }
            catch (NotSupportedException exception)
            { throw new InvalidDataException("C2 level-five post-trapdoor linked-list actor relocation remains unrecovered.", exception); }
            byte[] followupData = Convert.FromHexString(followup.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> followupRecords = ReadAllocations(followup.GetProperty("allocations"));
            Dictionary<ushort, byte[]> followupManagedRecords = session.World.Player.Items.ToDictionary(
                pair => pair.Key, pair => pair.Value);
            foreach (var pair in session.World.ObjectHandles)
                followupManagedRecords.TryAdd(pair.Value, session.World.MapObjects[pair.Key]);
            int dataDifference = FirstDifference(session.World.Player.Data, followupData, 0x6000);
            bool followupRecordsMatch = followupManagedRecords.Count == followupRecords.Count && followupRecords.All(pair =>
                followupManagedRecords.TryGetValue(pair.Key, out byte[]? current) && current.AsSpan().SequenceEqual(pair.Value));
            string followupMessage = string.Join("\n", followup.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()).Where(message => message is not null));
            if (!moved.Moved || followup.GetProperty("nativeReturn").GetInt32() != 0 || dataDifference >= 0 ||
                !followupRecordsMatch || moved.Message != (followupMessage.Length == 0 ? null : followupMessage))
                throw new InvalidDataException($"C2 level-five post-trapdoor linked-content actor relocation differs from native: moved={moved.Moved}, nativeReturn={followup.GetProperty("nativeReturn").GetInt32()}, data=0x{dataDifference:X4}, heap={followupRecordsMatch}, message='{moved.Message}'/'{followupMessage}'.");
        }
    }

    static void CompareGeneratedTrapdoorLevelFiveGenerator(NeImage image, JsonElement trace, byte[] sourceData,
        Dictionary<ushort, byte[]> sourceRecords, Dictionary<byte, byte[]> sourceObjects,
        Dictionary<byte, ushort> sourceHandles)
    {
        byte[] data = sourceData.ToArray();
        Dictionary<ushort, byte[]> records = sourceRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        Dictionary<byte, byte[]> objects = sourceObjects.ToDictionary(pair => pair.Key, pair => records[sourceHandles[pair.Key]]);
        Dictionary<byte, ushort> handles = sourceHandles.ToDictionary(pair => pair.Key, pair => pair.Value);
        var world = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4ef0), records),
            (short)ItemStore.Word(data, 0x0388), (short)ItemStore.Word(data, 0x038a),
            new(data[0x4e23], data[0x4e22]), objects, handles);
        byte[] terrain = image.Data(image.Segments[17]);
        byte[] appearances = Enumerable.Range(0, 256).Select(tile => terrain[0xf6 + tile * 4]).ToArray();
        byte[] revealMarkers = Enumerable.Range(0, 256).Select(tile => terrain[0xf5 + tile * 4]).ToArray();
        int[] trap = trace.GetProperty("trap").EnumerateArray().Select(value => value.GetInt32()).ToArray();
        if (!EpisodeTwoPlayerMovementRules.MoveGeneratedDungeonFloorStep(data, appearances, revealMarkers,
                trace.GetProperty("action").GetUInt16(), allowSpikeTrap: true, advanceCalendar: false))
            throw new InvalidDataException("C2 level-five boundary replay did not enter the native trap cell.");
        var items = new ItemStore(world, image);
        _ = EpisodeTwoDungeonTrapActions.TriggerRandomTrapdoor(image, data, objects, handles, items,
            new((short)trap[0], (short)trap[1]));
        world = world with { Player = world.Player with { Items = items.Records.ToDictionary(pair => pair.Key, pair => pair.Value) } };
        ushort sourceCacheHandle = trace.GetProperty("sourceNextGlobalHandle").GetUInt16();
        EpisodeTwoLevelCacheRecovery.Save(world, sourceCacheHandle);
        world = EpisodeTwoLevelCacheRecovery.ClearActiveFloor(world, items);
        ItemStore.Put(data, 0x0096, 5);
        ItemStore.Put(data, 0x0388, data[0x3da0 + 5 * 36]);
        ItemStore.Put(data, 0x038a, data[0x3da1 + 5 * 36]);
        JsonElement nativeInput = trace.GetProperty("nativeGeneratorInput");
        byte[] expectedInputData = Convert.FromHexString(nativeInput.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> expectedInputRecords = ReadAllocations(nativeInput.GetProperty("allocations"));
        int inputDifference = FirstDifference(data, expectedInputData, 0x6000);
        bool inputRecordsMatch = items.Records.Count == expectedInputRecords.Count && expectedInputRecords.All(pair =>
            items.Records.TryGetValue(pair.Key, out byte[]? actual) && actual.AsSpan().SequenceEqual(pair.Value));
        if (inputDifference >= 0 || !inputRecordsMatch || items.NextHandle != nativeInput.GetProperty("nextHandle").GetUInt16())
            throw new InvalidDataException($"C2 level-five transition differs at native generator entry: data=0x{inputDifference:X4}, rng={ItemStore.Read32(data, 0x4fca):X8}/{ItemStore.Read32(expectedInputData, 0x4fca):X8}, records={items.Records.Count}/{expectedInputRecords.Count} match={inputRecordsMatch}, next={items.NextHandle:X4}/{nativeInput.GetProperty("nextHandle").GetUInt16():X4}, player=({data[0x4e23]},{data[0x4e22]})/({expectedInputData[0x4e23]},{expectedInputData[0x4e22]}).");
        uint seed = StartupClockRules.Sample(() => new DateTime(2026, 10, 23, 10, 20, 30, 400), StartupClockRules.CompiledDefault);
        world = EpisodeTwoGeneratedLevelBuilder.Create(image, world, items, seed);
        JsonElement nativeOutput = trace.GetProperty("nativeGeneratorOutput");
        byte[] expectedData = Convert.FromHexString(nativeOutput.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> expectedRecords = ReadAllocations(nativeOutput.GetProperty("allocations"));
        Dictionary<ushort, byte[]> actualRecords = items.Records.ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach (var pair in world.ObjectHandles) actualRecords.TryAdd(pair.Value, world.MapObjects[pair.Key]);
        int outputDifference = FirstDifference(data, expectedData, 0x6000);
        bool outputRecordsMatch = actualRecords.Count == expectedRecords.Count && expectedRecords.All(pair =>
            actualRecords.TryGetValue(pair.Key, out byte[]? actual) && actual.AsSpan().SequenceEqual(pair.Value));
        if (outputDifference >= 0 || !outputRecordsMatch || items.NextHandle != nativeOutput.GetProperty("nextHandle").GetUInt16())
            throw new InvalidDataException($"C2 level-five generated level differs from native output: data=0x{outputDifference:X4}, rng={ItemStore.Read32(data, 0x4fca):X8}/{ItemStore.Read32(expectedData, 0x4fca):X8}, records={actualRecords.Count}/{expectedRecords.Count} match={outputRecordsMatch}, next={items.NextHandle:X4}/{nativeOutput.GetProperty("nextHandle").GetUInt16():X4}.");
    }

    static void CheckLevelFiveSeedSearch(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-generated-level-seed-search-20261028-oracle.json.gz"));
        byte[] bytes = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(bytes)) != "4567d550651ff9b1edfe46e04d4d25ec3186f3928b01453761a630c89f591cfb")
            throw new InvalidDataException("C2 level-five seed Search fixture bytes changed.");
        using var file = new MemoryStream(bytes); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        if (root.GetProperty("resultSha256").GetString() != "b56c91739785326537e63aa5971e4ef7f0ef59b38a6c9e91d61c3a3f5760a994" ||
            root.GetProperty("parentFixtureSha256").GetString() != "1f54956434c46ab07add35d9de16d6f82d92fc8f2e04a8d2ab242efea9fa6a57")
            throw new InvalidDataException("C2 level-five seed Search fixture lineage changed.");
        JsonElement source = root.GetProperty("input"); byte[] data = Convert.FromHexString(source.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> records = ReadAllocations(source.GetProperty("allocations"));
        var mapObjects = new Dictionary<byte, byte[]>(); var objectHandles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(data, 0x4A66 + index * 2);
            if (handle != 0 && records.TryGetValue(handle, out byte[]? record))
            { mapObjects.Add((byte)index, record); objectHandles.Add((byte)index, handle); }
        }
        var world = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4EF0), records),
            (short)ItemStore.Word(data, 0x0388), (short)ItemStore.Word(data, 0x038A),
            new(data[0x4E23], data[0x4E22]), mapObjects, objectHandles);
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false,
            showPartOneStory: false, movementAllowed: true, generatedFloorNextHandle: source.GetProperty("nextHandle").GetUInt16());
        EpisodeTwoMoveResult actual = session.Move(42); JsonElement expected = root.GetProperty("result");
        byte[] expectedData = Convert.FromHexString(expected.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> expectedRecords = ReadAllocations(expected.GetProperty("allocations"));
        bool recordsMatch = expectedRecords.Count == session.World.Player.Items.Count && expectedRecords.All(pair =>
            session.World.Player.Items.TryGetValue(pair.Key, out byte[]? record) && record.AsSpan().SequenceEqual(pair.Value));
        string expectedMessage = string.Join("\n", expected.GetProperty("statusCalls").EnumerateArray().Select(call => call[1].GetString()));
        byte[] actualData = session.World.Player.Data;
        int dataDifference = Enumerable.Range(0, 0x6000).FirstOrDefault(i => actualData[i] != expectedData[i], -1);
        bool globalDataMatches = actualData.AsSpan(0x7000, 0x3E8C).SequenceEqual(expectedData.AsSpan(0x7000, 0x3E8C)) &&
            actualData.AsSpan(0xB000, 0x2000).SequenceEqual(expectedData.AsSpan(0xB000, 0x2000));
        ushort expectedNext = expected.GetProperty("nextHandle").GetUInt16();
        if (!actual.Moved || (actual.Message ?? "") != expectedMessage ||
            !actualData.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
            !globalDataMatches ||
            !recordsMatch || session.GeneratedFloorNextHandle != expectedNext)
            throw new InvalidDataException($"C2 level-five seed Search differs from native: moved={actual.Moved}, message='{actual.Message}', expected='{expectedMessage}', data@{dataDifference:x4}, globalMatch={globalDataMatches}, records={session.World.Player.Items.Count}/{expectedRecords.Count} match={recordsMatch}, next={session.GeneratedFloorNextHandle:x4}/{expectedNext:x4}.");
        Console.WriteLine("PASS C2 level-five seed Search: native secret-door reveal, gameplay data, non-stack globals and every logical allocation match.");

        string entryPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-generated-level-seed-search-entry-20261028-oracle.json.gz"));
        byte[] entryBytes = File.ReadAllBytes(entryPath);
        if (Convert.ToHexStringLower(SHA256.HashData(entryBytes)) != "a99cdc0ce75006bf7b7a60d43dc85055758e142c13b7baae5a1da2b0c13920e6")
            throw new InvalidDataException("C2 level-five seed secret-door entry fixture bytes changed.");
        using var entryFile = new MemoryStream(entryBytes); using var entryGzip = new GZipStream(entryFile, CompressionMode.Decompress);
        using JsonDocument entryFixture = JsonDocument.Parse(entryGzip); JsonElement entryRoot = entryFixture.RootElement;
        if (entryRoot.GetProperty("resultSha256").GetString() != "fd61fbf5414aa372f74c1cca3266e4463e758c47ebebf214b12d1716e277dc1a" ||
            entryRoot.GetProperty("parentFixtureSha256").GetString() != "4567d550651ff9b1edfe46e04d4d25ec3186f3928b01453761a630c89f591cfb")
            throw new InvalidDataException("C2 level-five seed secret-door entry lineage changed.");
        EpisodeTwoMoveResult entry = session.Move(3); JsonElement expectedEntry = entryRoot.GetProperty("result");
        byte[] expectedEntryData = Convert.FromHexString(expectedEntry.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> expectedEntryRecords = ReadAllocations(expectedEntry.GetProperty("allocations"));
        bool entryRecordsMatch = expectedEntryRecords.Count == session.World.Player.Items.Count && expectedEntryRecords.All(pair =>
            session.World.Player.Items.TryGetValue(pair.Key, out byte[]? record) && record.AsSpan().SequenceEqual(pair.Value));
        byte[] entryData = session.World.Player.Data;
        bool entryGlobalMatches = entryData.AsSpan(0x7000, 0x3E8C).SequenceEqual(expectedEntryData.AsSpan(0x7000, 0x3E8C)) &&
            entryData.AsSpan(0xB000, 0x2000).SequenceEqual(expectedEntryData.AsSpan(0xB000, 0x2000));
        if (!entry.Moved || (entry.Message ?? "") != "" || entryData[0x4E23] != 20 || entryData[0x4E22] != 18 ||
            !entryData.AsSpan(0, 0x6000).SequenceEqual(expectedEntryData.AsSpan(0, 0x6000)) || !entryGlobalMatches ||
            !entryRecordsMatch || session.GeneratedFloorNextHandle != expectedEntry.GetProperty("nextHandle").GetUInt16())
            throw new InvalidDataException($"C2 level-five seed secret-door entry differs from native: moved={entry.Moved}, message='{entry.Message}', position=({entryData[0x4E23]},{entryData[0x4E22]}), globalMatch={entryGlobalMatches}, records={session.World.Player.Items.Count}/{expectedEntryRecords.Count} match={entryRecordsMatch}.");
        Console.WriteLine("PASS C2 level-five seed secret-door entry: native door opening, player position, clock/RNG and every logical allocation match.");
    }

    static void CheckLevelFiveAlternateSeedStairRoute(NeImage image)
    {
        string rootPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra"));
        byte[] parentBytes = File.ReadAllBytes(Path.Combine(rootPath, "episode-2-generated-level-generator-level5-alt-seed-20261107.json.gz"));
        byte[] routeBytes = File.ReadAllBytes(Path.Combine(rootPath, "episode-2-generated-level5-20261107-stair-route-oracle.json.gz"));
        string parentFixtureHash = Convert.ToHexStringLower(SHA256.HashData(parentBytes));
        string routeFixtureHash = Convert.ToHexStringLower(SHA256.HashData(routeBytes));
        if (parentFixtureHash != "8b2fcbb4861b2949d8c62fcb6f7a204e87f6495d74b7ac9b954d323598397528" ||
            routeFixtureHash != "b6ac737fddcf1fa46ec55b50e472823f97c5fda68df54eacf84cd5662c340303")
            throw new InvalidDataException($"C2 alternate-seed stair-route fixture bytes changed: {rootPath}, parent {parentFixtureHash}, route {routeFixtureHash}.");
        using var parentStream = new MemoryStream(parentBytes); using var parentGzip = new GZipStream(parentStream, CompressionMode.Decompress);
        using JsonDocument parentDocument = JsonDocument.Parse(parentGzip);
        using var routeStream = new MemoryStream(routeBytes); using var routeGzip = new GZipStream(routeStream, CompressionMode.Decompress);
        using JsonDocument routeDocument = JsonDocument.Parse(routeGzip);
        JsonElement parent = parentDocument.RootElement, route = routeDocument.RootElement;
        if (image.Sha256 != SourceHash || parent.GetProperty("resultSha256").GetString() != "709bca620761225d2e4e8a61ce7ea01193a960bd2623090f13ede103ad2e4050" ||
            route.GetProperty("parentFixtureSha256").GetString() != "8b2fcbb4861b2949d8c62fcb6f7a204e87f6495d74b7ac9b954d323598397528" ||
            route.GetProperty("parentResultSha256").GetString() != "709bca620761225d2e4e8a61ce7ea01193a960bd2623090f13ede103ad2e4050" ||
            route.GetProperty("resultSha256").GetString() != "e93320b499717d8906321ad6b8e5b8478fa28d1f19cfd484892f1fefcfe7d61a")
            throw new InvalidDataException("C2 alternate-seed stair-route fixture lineage changed.");

        byte[] data = Convert.FromHexString(parent.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> records = ReadAllocations(parent.GetProperty("allocations"));
        var mapObjects = new Dictionary<byte, byte[]>(); var objectHandles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(data, 0x4A66 + index * 2);
            if (handle != 0 && records.TryGetValue(handle, out byte[]? record))
            { mapObjects.Add((byte)index, record); objectHandles.Add((byte)index, handle); }
        }
        var world = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4EF0), records),
            (short)ItemStore.Word(data, 0x0388), (short)ItemStore.Word(data, 0x038A),
            new(data[0x4E23], data[0x4E22]), mapObjects, objectHandles);
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false,
            showPartOneStory: false, movementAllowed: true,
            readLocalClock: () => new DateTime(2026, 10, 23, 10, 20, 30, 400),
            startupTimeZone: StartupClockRules.CompiledDefault,
            generatedFloorNextHandle: parent.GetProperty("allocator").GetProperty("nextHandle").GetUInt16());
        JsonElement descent = route.GetProperty("descent");
        byte[] routeEntryData = data.ToArray();
        Dictionary<ushort, byte[]> routeEntryRecords = records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        Dictionary<byte, ushort> routeEntryObjectHandles = objectHandles.ToDictionary();
        EpisodeTwoStartSession CreateSessionAtLevelSix()
        {
            byte[] branchData = routeEntryData.ToArray();
            Dictionary<ushort, byte[]> branchRecords = routeEntryRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            var branchObjects = new Dictionary<byte, byte[]>();
            foreach (var pair in routeEntryObjectHandles)
                branchObjects.Add(pair.Key, branchRecords[pair.Value]);
            var branchWorld = new RecoveredEpisodeTwoStartWorld(
                new RecoveredEpisodeTwoNewPlayer(branchData, ItemStore.Word(branchData, 0x4EF0), branchRecords),
                (short)ItemStore.Word(branchData, 0x0388), (short)ItemStore.Word(branchData, 0x038A),
                new(branchData[0x4E23], branchData[0x4E22]), branchObjects, routeEntryObjectHandles.ToDictionary());
            var branchSession = new EpisodeTwoStartSession(image, branchWorld, importedPartOne: false,
                showPartOneStory: false, movementAllowed: true,
                readLocalClock: () => new DateTime(2026, 10, 23, 10, 20, 30, 400),
                startupTimeZone: StartupClockRules.CompiledDefault,
                generatedFloorNextHandle: parent.GetProperty("allocator").GetProperty("nextHandle").GetUInt16());
            foreach (JsonElement step in route.GetProperty("steps").EnumerateArray())
                branchSession.Move(step.GetProperty("action").GetUInt16());
            branchSession.Move(descent.GetProperty("action").GetUInt16());
            return branchSession;
        }

        bool[] nativeStackWrites = new bool[0xD000];
        foreach (JsonElement step in route.GetProperty("steps").EnumerateArray())
        {
            EpisodeTwoMoveResult actual = session.Move(step.GetProperty("action").GetUInt16());
            byte[] actualData = session.World.Player.Data;
            byte[] expectedData = Convert.FromHexString(step.GetProperty("dataSegment").GetString()!);
            int minimumStackPointer = step.GetProperty("minimumStackPointer").GetInt32();
            bool nativeSearchStack = step.GetProperty("kind").GetString() == "search";
            if (nativeSearchStack ? minimumStackPointer is < 0x7000 or > 0xAFFF : minimumStackPointer is < 0xD000 or > 0xFFFF)
                throw new InvalidDataException("C2 alternate-seed stair route has an invalid native stack boundary.");
            foreach (JsonElement range in step.GetProperty("stackWrites").EnumerateArray())
            {
                int start = range[0].GetInt32(), length = range[1].GetInt32();
                if (start < 0xA000 || start + length > 0xB000)
                    throw new InvalidDataException("C2 alternate-seed Search fixture contains an out-of-stack write range.");
                Array.Fill(nativeStackWrites, true, start, length);
            }
            int dataDifference = Enumerable.Range(0, 0x6000).FirstOrDefault(offset => actualData[offset] != expectedData[offset], -1);
            if (dataDifference < 0)
                dataDifference = Enumerable.Range(0x7000, 0x6000).FirstOrDefault(offset =>
                    !nativeStackWrites[offset] && actualData[offset] != expectedData[offset], -1);
            bool gameplayMatches = dataDifference < 0;
            Dictionary<ushort, byte[]> expectedRecords = ReadAllocations(step.GetProperty("allocations"));
            bool recordsMatch = expectedRecords.Count == session.World.Player.Items.Count && expectedRecords.All(pair =>
                session.World.Player.Items.TryGetValue(pair.Key, out byte[]? record) && record.AsSpan().SequenceEqual(pair.Value));
            string expectedMessage = string.Join("\n", step.GetProperty("statusCalls").EnumerateArray().Select(call => call[1].GetString()));
            JsonElement expectedPlayer = step.GetProperty("player");
            if (!actual.Moved || (actual.Message ?? "") != expectedMessage || !gameplayMatches ||
                !recordsMatch || session.GeneratedFloorNextHandle != step.GetProperty("nextHandle").GetUInt16() ||
                actualData[0x4E23] != expectedPlayer.GetProperty("x").GetByte() ||
                actualData[0x4E22] != expectedPlayer.GetProperty("y").GetByte() ||
                ItemStore.Word(actualData, 0x4E02) != unchecked((ushort)expectedPlayer.GetProperty("health").GetInt32()))
            {
                throw new InvalidDataException($"C2 alternate-seed stair route action{step.GetProperty("action").GetUInt16()} differs from native: kind={step.GetProperty("kind").GetString()}, position=({actualData[0x4E23]},{actualData[0x4E22]})/({expectedPlayer.GetProperty("x").GetByte()},{expectedPlayer.GetProperty("y").GetByte()}), firstDifference={(dataDifference < 0 ? "none" : $"{dataDifference:x4}:{actualData[dataDifference]:x2}!={expectedData[dataDifference]:x2}")}, records={session.World.Player.Items.Count}/{expectedRecords.Count} match={recordsMatch}, message='{actual.Message}'/'{expectedMessage}'.");
            }
        }
        byte[] finalData = session.World.Player.Data;
        if (finalData[0x4E23] != 29 || finalData[0x4E22] != 12 || finalData[0x0CF2 + (12 * 64 + 29) * 3] != 0x13)
            throw new InvalidDataException("C2 alternate-seed native route did not end on the level-five down stair.");
        string stairFrontierPath = Path.Combine(rootPath, "episode-2-generated-level5-stair-frontier-oracle.json.gz");
        byte[] stairFrontierBytes = File.ReadAllBytes(stairFrontierPath);
        if (Convert.ToHexStringLower(SHA256.HashData(stairFrontierBytes)) != "7d23e2213fb02d8fa21047ee8771841db4be85689e38b9d90365ad69259567ee")
            throw new InvalidDataException("C2 level-five stair-frontier fixture bytes changed.");
        using var stairFrontierStream = new MemoryStream(stairFrontierBytes);
        using var stairFrontierGzip = new GZipStream(stairFrontierStream, CompressionMode.Decompress);
        using JsonDocument stairFrontierDocument = JsonDocument.Parse(stairFrontierGzip);
        JsonElement stairFrontier = stairFrontierDocument.RootElement;
        if (stairFrontier.GetProperty("parentFixtureSha256").GetString() != routeFixtureHash ||
            stairFrontier.GetProperty("parentResultSha256").GetString() != route.GetProperty("resultSha256").GetString() ||
            stairFrontier.GetProperty("resultSha256").GetString() != "bd692ee6f6c13972c2ac04b8dcf45c2726e1984e340b7a972055dd0711183381" ||
            stairFrontier.GetProperty("cases").GetArrayLength() != 8)
            throw new InvalidDataException("C2 level-five stair-frontier fixture lineage changed.");
        int matchedStairFrontier = 0;
        foreach (JsonElement frontier in stairFrontier.GetProperty("cases").EnumerateArray())
        {
            byte[] branchData = finalData.ToArray();
            Dictionary<ushort, byte[]> branchRecords = session.World.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            Dictionary<byte, ushort> branchObjectHandles = session.World.ObjectHandles.ToDictionary();
            var branchObjects = branchObjectHandles.ToDictionary(pair => pair.Key, pair => branchRecords[pair.Value]);
            var branchWorld = new RecoveredEpisodeTwoStartWorld(
                new RecoveredEpisodeTwoNewPlayer(branchData, ItemStore.Word(branchData, 0x4EF0), branchRecords),
                (short)ItemStore.Word(branchData, 0x0388), (short)ItemStore.Word(branchData, 0x038A),
                new(branchData[0x4E23], branchData[0x4E22]), branchObjects, branchObjectHandles);
            var branchSession = new EpisodeTwoStartSession(image, branchWorld, importedPartOne: false,
                showPartOneStory: false, movementAllowed: true,
                readLocalClock: () => new DateTime(2026, 10, 23, 10, 20, 30, 400),
                startupTimeZone: StartupClockRules.CompiledDefault,
                generatedFloorNextHandle: session.GeneratedFloorNextHandle);
            EpisodeTwoMoveResult branchMove = branchSession.Move(frontier.GetProperty("action").GetUInt16());
            JsonElement state = frontier.GetProperty("output");
            byte[] expectedData = Convert.FromHexString(state.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedRecords = ReadAllocations(state.GetProperty("allocations"));
            JsonElement expectedPlayer = state.GetProperty("player");
            string expectedMessage = string.Join("\n", frontier.GetProperty("statusDelta").EnumerateArray()
                .Select(call => call[1].GetString()));
            bool recordsMatch = expectedRecords.Count == branchSession.World.Player.Items.Count &&
                expectedRecords.All(pair => branchSession.World.Player.Items.TryGetValue(pair.Key, out byte[]? record) &&
                    record.AsSpan().SequenceEqual(pair.Value));
            int difference = Enumerable.Range(0, 0x6000).FirstOrDefault(offset =>
                branchSession.World.Player.Data[offset] != expectedData[offset], -1);
            if (!branchMove.Moved || frontier.GetProperty("nativeReturn").GetInt32() == 0 ||
                (branchMove.Message ?? "") != expectedMessage || difference >= 0 || !recordsMatch ||
                branchSession.GeneratedFloorNextHandle != state.GetProperty("nextHandle").GetUInt16() ||
                branchSession.World.Player.Data[0x4E23] != expectedPlayer.GetProperty("x").GetByte() ||
                branchSession.World.Player.Data[0x4E22] != expectedPlayer.GetProperty("y").GetByte() ||
                ItemStore.Word(branchSession.World.Player.Data, 0x4E02) != unchecked((ushort)expectedPlayer.GetProperty("health").GetInt32()))
                throw new InvalidDataException($"C2 level-five stair frontier action{frontier.GetProperty("action").GetUInt16()} differs from native: moved={branchMove.Moved}, position=({branchSession.World.Player.Data[0x4E23]},{branchSession.World.Player.Data[0x4E22]})/({expectedPlayer.GetProperty("x").GetByte()},{expectedPlayer.GetProperty("y").GetByte()}), health={ItemStore.Word(branchSession.World.Player.Data, 0x4E02)}/{expectedPlayer.GetProperty("health").GetInt32()}, dataDifference={(difference < 0 ? "none" : $"{difference:x4}")}, recordsMatch={recordsMatch}, message='{branchMove.Message}'/'{expectedMessage}'.");
            matchedStairFrontier++;
        }
        if (matchedStairFrontier != 8) throw new InvalidDataException("C2 level-five stair frontier is incomplete.");
        if (!descent.GetProperty("dispatcherReturned").GetBoolean() ||
            descent.GetProperty("dispatcherStop").ValueKind != JsonValueKind.Null ||
            descent.GetProperty("stages").EnumerateObject().Select(stage => stage.Name).SequenceEqual(
                new[] { "beforeContainers", "floorItems", "beforeTraps", "afterTraps" }) is false ||
            descent.GetProperty("minimumStackPointer").GetUInt16() != 0xbdee ||
            descent.GetProperty("localLockCounts").EnumerateObject().Any() ||
            descent.GetProperty("allocations").GetArrayLength() != 189 ||
            descent.GetProperty("nextHandle").GetUInt16() != 0x618e)
            throw new InvalidDataException("C2 alternate level-five action10 fixture lacks a complete lock-safe native level-six transition.");
        foreach (JsonProperty stage in descent.GetProperty("stages").EnumerateObject())
        {
            byte[] stageData = Convert.FromHexString(stage.Value.GetProperty("data").GetString()!);
            if (ItemStore.Word(stageData, 0x0096) != 6 || ItemStore.Word(stageData, 0x0388) != 64 ||
                stage.Value.GetProperty("allocations").GetArrayLength() != stage.Name switch
                {
                    "beforeContainers" => 129,
                    "floorItems" => 173,
                    "beforeTraps" => 185,
                    "afterTraps" => 189,
                    _ => -1
                })
                throw new InvalidDataException($"C2 alternate level-five descent has an invalid native level-six {stage.Name} population stage.");
        }
        EpisodeTwoMoveResult descentResult = session.Move(descent.GetProperty("action").GetUInt16());
        byte[] managedLevelSix = session.World.Player.Data;
        byte[] nativeLevelSix = Convert.FromHexString(descent.GetProperty("dataSegment").GetString()!);
        int levelSixDifference = Enumerable.Range(0, 0x6000).FirstOrDefault(offset =>
            managedLevelSix[offset] != nativeLevelSix[offset], -1);
        Dictionary<ushort, byte[]> nativeLevelSixRecords = ReadAllocations(descent.GetProperty("allocations"));
        bool levelSixRecordsMatch = nativeLevelSixRecords.Count == session.World.Player.Items.Count &&
            nativeLevelSixRecords.All(pair => session.World.Player.Items.TryGetValue(pair.Key, out byte[]? record) &&
                record.AsSpan().SequenceEqual(pair.Value));
        if (!descentResult.Moved || (descentResult.Message ?? "") != "" || levelSixDifference >= 0 ||
            !levelSixRecordsMatch || session.GeneratedFloorNextHandle != descent.GetProperty("nextHandle").GetUInt16() ||
            managedLevelSix[0x4e23] != nativeLevelSix[0x4e23] || managedLevelSix[0x4e22] != nativeLevelSix[0x4e22])
            throw new InvalidDataException("C2 alternate level-five action10 differs from the complete native level-six transition.");
        string firstMovesPath = Path.Combine(rootPath, "episode-2-generated-level6-20261107-first-moves-oracle.json.gz");
        byte[] firstMovesBytes = File.ReadAllBytes(firstMovesPath);
        if (Convert.ToHexStringLower(SHA256.HashData(firstMovesBytes)) != "fefa01a2fa4633906bd138cc054e6d00f4b29e51373f7408a7b969fa1a8294a7")
            throw new InvalidDataException("C2 alternate level-six first-moves fixture bytes changed.");
        using var firstMovesStream = new MemoryStream(firstMovesBytes);
        using var firstMovesGzip = new GZipStream(firstMovesStream, CompressionMode.Decompress);
        using JsonDocument firstMovesDocument = JsonDocument.Parse(firstMovesGzip);
        JsonElement firstMoves = firstMovesDocument.RootElement;
        if (firstMoves.GetProperty("resultSha256").GetString() != "ead09da3be31c7377d6ba6d6ba3dd0fff15c815900366184227c58d2d63ac9c3" ||
            firstMoves.GetProperty("parentFixtureSha256").GetString() != routeFixtureHash ||
            firstMoves.GetProperty("parentResultSha256").GetString() != route.GetProperty("resultSha256").GetString())
            throw new InvalidDataException("C2 alternate level-six first-moves fixture lineage changed.");
        int matchedFirstMoves = 0;
        foreach (JsonElement firstMove in firstMoves.GetProperty("cases").EnumerateArray())
        {
            ushort action = firstMove.GetProperty("action").GetUInt16();
            EpisodeTwoStartSession branchSession = action == 1 ? session : CreateSessionAtLevelSix();
            EpisodeTwoMoveResult firstMoveResult = branchSession.Move(action);
            JsonElement firstMoveState = firstMove.GetProperty("state");
            byte[] firstMoveData = branchSession.World.Player.Data;
            byte[] expectedFirstMoveData = Convert.FromHexString(firstMoveState.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedFirstMoveRecords = ReadAllocations(firstMoveState.GetProperty("allocations"));
            string firstMoveMessage = string.Join("\n", firstMove.GetProperty("statusDelta").EnumerateArray().Select(call => call[1].GetString()));
            bool firstMoveRecordsMatch = expectedFirstMoveRecords.Count == branchSession.World.Player.Items.Count &&
                expectedFirstMoveRecords.All(pair => branchSession.World.Player.Items.TryGetValue(pair.Key, out byte[]? record) &&
                    record.AsSpan().SequenceEqual(pair.Value));
            if (!firstMoveResult.Moved || (firstMoveResult.Message ?? "") != firstMoveMessage ||
                !firstMoveData.AsSpan(0, 0x6000).SequenceEqual(expectedFirstMoveData.AsSpan(0, 0x6000)) ||
                !firstMoveRecordsMatch || branchSession.GeneratedFloorNextHandle != firstMoveState.GetProperty("nextHandle").GetUInt16() ||
                firstMoveData[0x4e23] != expectedFirstMoveData[0x4e23] || firstMoveData[0x4e22] != expectedFirstMoveData[0x4e22])
                throw new InvalidDataException($"C2 alternate-seed first level-six action{action} differs from native: moved={firstMoveResult.Moved}, position=({firstMoveData[0x4e23]},{firstMoveData[0x4e22]})/({expectedFirstMoveData[0x4e23]},{expectedFirstMoveData[0x4e22]}), records={branchSession.World.Player.Items.Count}/{expectedFirstMoveRecords.Count} match={firstMoveRecordsMatch}, message='{firstMoveResult.Message}'/'{firstMoveMessage}'.");
            matchedFirstMoves++;
        }
        string secondMovesPath = Path.Combine(rootPath, "episode-2-generated-level6-20261107-north-second-moves-oracle.json.gz");
        byte[] secondMovesBytes = File.ReadAllBytes(secondMovesPath);
        if (Convert.ToHexStringLower(SHA256.HashData(secondMovesBytes)) != "ad06e201736ad73868b61760a4b2c6524fc8967946c8a03512934aeb199f5bd2")
            throw new InvalidDataException("C2 alternate level-six north second-moves fixture bytes changed.");
        using var secondMovesStream = new MemoryStream(secondMovesBytes);
        using var secondMovesGzip = new GZipStream(secondMovesStream, CompressionMode.Decompress);
        using JsonDocument secondMovesDocument = JsonDocument.Parse(secondMovesGzip);
        JsonElement secondMoves = secondMovesDocument.RootElement;
        if (secondMoves.GetProperty("resultSha256").GetString() != "7946fd9607fea29986385104ee6f528de728089e7463355b51e57dd69245b77d" ||
            secondMoves.GetProperty("parentFixtureSha256").GetString() != Convert.ToHexStringLower(SHA256.HashData(firstMovesBytes)) ||
            secondMoves.GetProperty("parentResultSha256").GetString() != firstMoves.GetProperty("resultSha256").GetString() ||
            secondMoves.GetProperty("previousAction").GetUInt16() != 1)
            throw new InvalidDataException("C2 alternate level-six north second-moves fixture lineage changed.");
        int matchedSecondMoves = 0;
        foreach (JsonElement secondMove in secondMoves.GetProperty("cases").EnumerateArray())
        {
            ushort action = secondMove.GetProperty("action").GetUInt16();
            EpisodeTwoStartSession branchSession = action == 1 ? session : CreateSessionAtLevelSix();
            if (action != 1) branchSession.Move(1);
            EpisodeTwoMoveResult moveResult = branchSession.Move(action);
            JsonElement moveState = secondMove.GetProperty("state");
            byte[] moveData = branchSession.World.Player.Data;
            byte[] expectedMoveData = Convert.FromHexString(moveState.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedMoveRecords = ReadAllocations(moveState.GetProperty("allocations"));
            string moveMessage = string.Join("\n", secondMove.GetProperty("statusDelta").EnumerateArray().Select(call => call[1].GetString()));
            bool moveRecordsMatch = expectedMoveRecords.Count == branchSession.World.Player.Items.Count &&
                expectedMoveRecords.All(pair => branchSession.World.Player.Items.TryGetValue(pair.Key, out byte[]? record) &&
                    record.AsSpan().SequenceEqual(pair.Value));
            if (!moveResult.Moved || (moveResult.Message ?? "") != moveMessage ||
                !moveData.AsSpan(0, 0x6000).SequenceEqual(expectedMoveData.AsSpan(0, 0x6000)) ||
                !moveRecordsMatch || branchSession.GeneratedFloorNextHandle != moveState.GetProperty("nextHandle").GetUInt16() ||
                moveData[0x4e23] != expectedMoveData[0x4e23] || moveData[0x4e22] != expectedMoveData[0x4e22])
                throw new InvalidDataException($"C2 alternate-seed second level-six action{action} after north differs from native: moved={moveResult.Moved}, position=({moveData[0x4e23]},{moveData[0x4e22]})/({expectedMoveData[0x4e23]},{expectedMoveData[0x4e22]}), records={branchSession.World.Player.Items.Count}/{expectedMoveRecords.Count} match={moveRecordsMatch}, message='{moveResult.Message}'/'{moveMessage}'.");
            matchedSecondMoves++;
        }
        string thirdMovesPath = Path.Combine(rootPath, "episode-2-generated-level6-20261107-north-third-moves-oracle.json.gz");
        byte[] thirdMovesBytes = File.ReadAllBytes(thirdMovesPath);
        if (Convert.ToHexStringLower(SHA256.HashData(thirdMovesBytes)) != "08eaf02b0638dacac124742e2ef6a5ebfedd7aea78bbd28a3da7ead80310c325")
            throw new InvalidDataException("C2 alternate level-six north third-moves fixture bytes changed.");
        using var thirdMovesStream = new MemoryStream(thirdMovesBytes);
        using var thirdMovesGzip = new GZipStream(thirdMovesStream, CompressionMode.Decompress);
        using JsonDocument thirdMovesDocument = JsonDocument.Parse(thirdMovesGzip);
        JsonElement thirdMoves = thirdMovesDocument.RootElement;
        if (thirdMoves.GetProperty("resultSha256").GetString() != "6da0d5ac5f18796aca805b7e9ebcee18610d64bca2f3d05cdd38661011c0ed0f" ||
            thirdMoves.GetProperty("parentFixtureSha256").GetString() != Convert.ToHexStringLower(SHA256.HashData(secondMovesBytes)) ||
            thirdMoves.GetProperty("parentResultSha256").GetString() != secondMoves.GetProperty("resultSha256").GetString() ||
            thirdMoves.GetProperty("previousAction").GetUInt16() != 1)
            throw new InvalidDataException("C2 alternate level-six north third-moves fixture lineage changed.");
        int matchedThirdMoves = 0;
        foreach (JsonElement thirdMove in thirdMoves.GetProperty("cases").EnumerateArray())
        {
            ushort action = thirdMove.GetProperty("action").GetUInt16();
            EpisodeTwoStartSession branchSession = action == 1 ? session : CreateSessionAtLevelSix();
            if (action != 1) { branchSession.Move(1); branchSession.Move(1); }
            EpisodeTwoMoveResult moveResult = branchSession.Move(action);
            JsonElement moveState = thirdMove.GetProperty("state");
            byte[] moveData = branchSession.World.Player.Data;
            byte[] expectedMoveData = Convert.FromHexString(moveState.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedMoveRecords = ReadAllocations(moveState.GetProperty("allocations"));
            string moveMessage = string.Join("\n", thirdMove.GetProperty("statusDelta").EnumerateArray().Select(call => call[1].GetString()));
            bool moveRecordsMatch = expectedMoveRecords.Count == branchSession.World.Player.Items.Count &&
                expectedMoveRecords.All(pair => branchSession.World.Player.Items.TryGetValue(pair.Key, out byte[]? record) &&
                    record.AsSpan().SequenceEqual(pair.Value));
            if (!moveResult.Moved || (moveResult.Message ?? "") != moveMessage ||
                !moveData.AsSpan(0, 0x6000).SequenceEqual(expectedMoveData.AsSpan(0, 0x6000)) ||
                !moveRecordsMatch || branchSession.GeneratedFloorNextHandle != moveState.GetProperty("nextHandle").GetUInt16() ||
                moveData[0x4e23] != expectedMoveData[0x4e23] || moveData[0x4e22] != expectedMoveData[0x4e22])
                throw new InvalidDataException($"C2 alternate-seed third level-six action{action} after two north moves differs from native: moved={moveResult.Moved}, position=({moveData[0x4e23]},{moveData[0x4e22]})/({expectedMoveData[0x4e23]},{expectedMoveData[0x4e22]}), records={branchSession.World.Player.Items.Count}/{expectedMoveRecords.Count} match={moveRecordsMatch}, message='{moveResult.Message}'/'{moveMessage}'.");
            matchedThirdMoves++;
        }
        string fourthMovesPath = Path.Combine(rootPath, "episode-2-generated-level6-20261107-north-fourth-moves-oracle.json.gz");
        byte[] fourthMovesBytes = File.ReadAllBytes(fourthMovesPath);
        if (Convert.ToHexStringLower(SHA256.HashData(fourthMovesBytes)) != "a08b181af406be4819ac4df2cbb709f95a23ba033cbe24be548af5a9df1e3159")
            throw new InvalidDataException("C2 alternate level-six north fourth-moves fixture bytes changed.");
        using var fourthMovesStream = new MemoryStream(fourthMovesBytes);
        using var fourthMovesGzip = new GZipStream(fourthMovesStream, CompressionMode.Decompress);
        using JsonDocument fourthMovesDocument = JsonDocument.Parse(fourthMovesGzip);
        JsonElement fourthMoves = fourthMovesDocument.RootElement;
        if (fourthMoves.GetProperty("resultSha256").GetString() != "6a1803ea8f08ad4b6453ffc7204ceeac441ef051c24fe4f535443f3157db1148" ||
            fourthMoves.GetProperty("parentFixtureSha256").GetString() != Convert.ToHexStringLower(SHA256.HashData(thirdMovesBytes)) ||
            fourthMoves.GetProperty("parentResultSha256").GetString() != thirdMoves.GetProperty("resultSha256").GetString() ||
            fourthMoves.GetProperty("previousActions").GetArrayLength() != 2)
            throw new InvalidDataException("C2 alternate level-six north fourth-moves fixture lineage changed.");
        int matchedFourthMoves = 0;
        foreach (JsonElement fourthMove in fourthMoves.GetProperty("cases").EnumerateArray())
        {
            ushort action = fourthMove.GetProperty("action").GetUInt16();
            EpisodeTwoStartSession branchSession = action == 1 ? session : CreateSessionAtLevelSix();
            if (action != 1) { branchSession.Move(1); branchSession.Move(1); branchSession.Move(1); }
            EpisodeTwoMoveResult moveResult = branchSession.Move(action);
            JsonElement moveState = fourthMove.GetProperty("state");
            byte[] moveData = branchSession.World.Player.Data;
            byte[] expectedMoveData = Convert.FromHexString(moveState.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedMoveRecords = ReadAllocations(moveState.GetProperty("allocations"));
            string moveMessage = string.Join("\n", fourthMove.GetProperty("statusDelta").EnumerateArray().Select(call => call[1].GetString()));
            bool moveRecordsMatch = expectedMoveRecords.Count == branchSession.World.Player.Items.Count &&
                expectedMoveRecords.All(pair => branchSession.World.Player.Items.TryGetValue(pair.Key, out byte[]? record) &&
                    record.AsSpan().SequenceEqual(pair.Value));
            bool expectedMoved = fourthMove.GetProperty("nativeReturn").GetInt32() != 0;
            if (moveResult.Moved != expectedMoved || (moveResult.Message ?? "") != moveMessage ||
                !moveData.AsSpan(0, 0x6000).SequenceEqual(expectedMoveData.AsSpan(0, 0x6000)) ||
                !moveRecordsMatch || branchSession.GeneratedFloorNextHandle != moveState.GetProperty("nextHandle").GetUInt16() ||
                moveData[0x4e23] != expectedMoveData[0x4e23] || moveData[0x4e22] != expectedMoveData[0x4e22])
                throw new InvalidDataException($"C2 alternate-seed fourth level-six action{action} after three north moves differs from native: moved={moveResult.Moved}/{expectedMoved}, position=({moveData[0x4e23]},{moveData[0x4e22]})/({expectedMoveData[0x4e23]},{expectedMoveData[0x4e22]}), records={branchSession.World.Player.Items.Count}/{expectedMoveRecords.Count} match={moveRecordsMatch}, message='{moveResult.Message}'/'{moveMessage}'.");
            matchedFourthMoves++;
        }
        string fifthMovesPath = Path.Combine(rootPath, "episode-2-generated-level6-20261107-north-east-fifth-moves-oracle.json.gz");
        byte[] fifthMovesBytes = File.ReadAllBytes(fifthMovesPath);
        if (Convert.ToHexStringLower(SHA256.HashData(fifthMovesBytes)) != "15e002e759170cef2e1078abd2946309b7fdb70a50ae42379b3ffb87ba82545e")
            throw new InvalidDataException("C2 alternate level-six north-east fifth-moves fixture bytes changed.");
        using var fifthMovesStream = new MemoryStream(fifthMovesBytes);
        using var fifthMovesGzip = new GZipStream(fifthMovesStream, CompressionMode.Decompress);
        using JsonDocument fifthMovesDocument = JsonDocument.Parse(fifthMovesGzip);
        JsonElement fifthMoves = fifthMovesDocument.RootElement;
        if (fifthMoves.GetProperty("resultSha256").GetString() != "94ccb8f4a47b7616a1b282ac8e921dbc74c437ccf0043826c3f30461d40fa8c7" ||
            fifthMoves.GetProperty("parentFixtureSha256").GetString() != Convert.ToHexStringLower(SHA256.HashData(fourthMovesBytes)) ||
            fifthMoves.GetProperty("parentResultSha256").GetString() != fourthMoves.GetProperty("resultSha256").GetString() ||
            fifthMoves.GetProperty("previousActions").GetArrayLength() != 3 || fifthMoves.GetProperty("previousAction").GetUInt16() != 3)
            throw new InvalidDataException("C2 alternate level-six north-east fifth-moves fixture lineage changed.");
        int matchedFifthMoves = 0;
        foreach (JsonElement fifthMove in fifthMoves.GetProperty("cases").EnumerateArray())
        {
            ushort action = fifthMove.GetProperty("action").GetUInt16();
            EpisodeTwoStartSession branchSession = CreateSessionAtLevelSix();
            branchSession.Move(1); branchSession.Move(1); branchSession.Move(1); branchSession.Move(3);
            EpisodeTwoMoveResult moveResult = branchSession.Move(action);
            JsonElement moveState = fifthMove.GetProperty("state");
            byte[] moveData = branchSession.World.Player.Data;
            byte[] expectedMoveData = Convert.FromHexString(moveState.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedMoveRecords = ReadAllocations(moveState.GetProperty("allocations"));
            string moveMessage = string.Join("\n", fifthMove.GetProperty("statusDelta").EnumerateArray().Select(call => call[1].GetString()));
            bool moveRecordsMatch = expectedMoveRecords.Count == branchSession.World.Player.Items.Count &&
                expectedMoveRecords.All(pair => branchSession.World.Player.Items.TryGetValue(pair.Key, out byte[]? record) &&
                    record.AsSpan().SequenceEqual(pair.Value));
            bool expectedMoved = fifthMove.GetProperty("nativeReturn").GetInt32() != 0;
            if (moveResult.Moved != expectedMoved || (moveResult.Message ?? "") != moveMessage ||
                !moveData.AsSpan(0, 0x6000).SequenceEqual(expectedMoveData.AsSpan(0, 0x6000)) ||
                !moveRecordsMatch || branchSession.GeneratedFloorNextHandle != moveState.GetProperty("nextHandle").GetUInt16() ||
                moveData[0x4e23] != expectedMoveData[0x4e23] || moveData[0x4e22] != expectedMoveData[0x4e22])
                throw new InvalidDataException($"C2 alternate-seed fifth level-six action{action} after north/north/north/east differs from native: moved={moveResult.Moved}/{expectedMoved}, position=({moveData[0x4e23]},{moveData[0x4e22]})/({expectedMoveData[0x4e23]},{expectedMoveData[0x4e22]}), records={branchSession.World.Player.Items.Count}/{expectedMoveRecords.Count} match={moveRecordsMatch}, message='{moveResult.Message}'/'{moveMessage}'.");
            matchedFifthMoves++;
        }
        string sixthMovesPath = Path.Combine(rootPath, "episode-2-generated-level6-20261107-north-east-south-sixth-moves-oracle.json.gz");
        byte[] sixthMovesBytes = File.ReadAllBytes(sixthMovesPath);
        if (Convert.ToHexStringLower(SHA256.HashData(sixthMovesBytes)) != "6b28beacd326abaacbd96a392f743ed539f8d30afd3a0c5f7305fae33bd833d4")
            throw new InvalidDataException("C2 alternate level-six north-east-south sixth-moves fixture bytes changed.");
        using var sixthMovesStream = new MemoryStream(sixthMovesBytes);
        using var sixthMovesGzip = new GZipStream(sixthMovesStream, CompressionMode.Decompress);
        using JsonDocument sixthMovesDocument = JsonDocument.Parse(sixthMovesGzip);
        JsonElement sixthMoves = sixthMovesDocument.RootElement;
        if (sixthMoves.GetProperty("resultSha256").GetString() != "f9abc2781ba296d66472cde00672e1dfc064e2125dab2baa5d58fcf7125fd330" ||
            sixthMoves.GetProperty("parentFixtureSha256").GetString() != Convert.ToHexStringLower(SHA256.HashData(fifthMovesBytes)) ||
            sixthMoves.GetProperty("parentResultSha256").GetString() != fifthMoves.GetProperty("resultSha256").GetString() ||
            sixthMoves.GetProperty("previousActions").GetArrayLength() != 4 || sixthMoves.GetProperty("previousAction").GetUInt16() != 5)
            throw new InvalidDataException("C2 alternate level-six north-east-south sixth-moves fixture lineage changed.");
        int matchedSixthMoves = 0;
        foreach (JsonElement sixthMove in sixthMoves.GetProperty("cases").EnumerateArray())
        {
            ushort action = sixthMove.GetProperty("action").GetUInt16();
            EpisodeTwoStartSession branchSession = CreateSessionAtLevelSix();
            branchSession.Move(1); branchSession.Move(1); branchSession.Move(1); branchSession.Move(3); branchSession.Move(5);
            EpisodeTwoMoveResult moveResult = branchSession.Move(action);
            JsonElement moveState = sixthMove.GetProperty("state");
            byte[] moveData = branchSession.World.Player.Data;
            byte[] expectedMoveData = Convert.FromHexString(moveState.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedMoveRecords = ReadAllocations(moveState.GetProperty("allocations"));
            string moveMessage = string.Join("\n", sixthMove.GetProperty("statusDelta").EnumerateArray().Select(call => call[1].GetString()));
            bool moveRecordsMatch = expectedMoveRecords.Count == branchSession.World.Player.Items.Count &&
                expectedMoveRecords.All(pair => branchSession.World.Player.Items.TryGetValue(pair.Key, out byte[]? record) &&
                    record.AsSpan().SequenceEqual(pair.Value));
            bool expectedMoved = sixthMove.GetProperty("nativeReturn").GetInt32() != 0;
            if (moveResult.Moved != expectedMoved || (moveResult.Message ?? "") != moveMessage ||
                !moveData.AsSpan(0, 0x6000).SequenceEqual(expectedMoveData.AsSpan(0, 0x6000)) ||
                !moveRecordsMatch || branchSession.GeneratedFloorNextHandle != moveState.GetProperty("nextHandle").GetUInt16() ||
                moveData[0x4e23] != expectedMoveData[0x4e23] || moveData[0x4e22] != expectedMoveData[0x4e22])
                throw new InvalidDataException($"C2 alternate-seed sixth level-six action{action} after north/north/north/east/south differs from native: moved={moveResult.Moved}/{expectedMoved}, position=({moveData[0x4e23]},{moveData[0x4e22]})/({expectedMoveData[0x4e23]},{expectedMoveData[0x4e22]}), records={branchSession.World.Player.Items.Count}/{expectedMoveRecords.Count} match={moveRecordsMatch}, message='{moveResult.Message}'/'{moveMessage}'.");
            matchedSixthMoves++;
        }
        string seventhMovesPath = Path.Combine(rootPath, "episode-2-generated-level6-20261107-north-east-south-south-seventh-moves-oracle.json.gz");
        byte[] seventhMovesBytes = File.ReadAllBytes(seventhMovesPath);
        if (Convert.ToHexStringLower(SHA256.HashData(seventhMovesBytes)) != "8dca04da1fcb06c52609941dee7a2e1afc8f61a63ac64a4f9b106cefe73855af")
            throw new InvalidDataException("C2 alternate level-six north-east-south-south seventh-moves fixture bytes changed.");
        using var seventhMovesStream = new MemoryStream(seventhMovesBytes);
        using var seventhMovesGzip = new GZipStream(seventhMovesStream, CompressionMode.Decompress);
        using JsonDocument seventhMovesDocument = JsonDocument.Parse(seventhMovesGzip);
        JsonElement seventhMoves = seventhMovesDocument.RootElement;
        if (seventhMoves.GetProperty("resultSha256").GetString() != "f0f44536f4f91d52750a1d63b141b3ad46e35c90a2cc994e5e6a82e9ed789e96" ||
            seventhMoves.GetProperty("parentFixtureSha256").GetString() != Convert.ToHexStringLower(SHA256.HashData(sixthMovesBytes)) ||
            seventhMoves.GetProperty("parentResultSha256").GetString() != sixthMoves.GetProperty("resultSha256").GetString() ||
            seventhMoves.GetProperty("previousActions").GetArrayLength() != 6 || seventhMoves.GetProperty("previousAction").GetUInt16() != 5)
            throw new InvalidDataException("C2 alternate level-six north-east-south-south seventh-moves fixture lineage changed.");
        int matchedSeventhMoves = 0;
        foreach (JsonElement seventhMove in seventhMoves.GetProperty("cases").EnumerateArray())
        {
            ushort action = seventhMove.GetProperty("action").GetUInt16();
            EpisodeTwoStartSession branchSession = CreateSessionAtLevelSix();
            branchSession.Move(1); branchSession.Move(1); branchSession.Move(1); branchSession.Move(3);
            branchSession.Move(5); branchSession.Move(5);
            EpisodeTwoMoveResult moveResult = branchSession.Move(action);
            JsonElement moveState = seventhMove.GetProperty("state");
            byte[] moveData = branchSession.World.Player.Data;
            byte[] expectedMoveData = Convert.FromHexString(moveState.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedMoveRecords = ReadAllocations(moveState.GetProperty("allocations"));
            string moveMessage = string.Join("\n", seventhMove.GetProperty("statusDelta").EnumerateArray().Select(call => call[1].GetString()));
            bool moveRecordsMatch = expectedMoveRecords.Count == branchSession.World.Player.Items.Count &&
                expectedMoveRecords.All(pair => branchSession.World.Player.Items.TryGetValue(pair.Key, out byte[]? record) &&
                    record.AsSpan().SequenceEqual(pair.Value));
            bool expectedMoved = seventhMove.GetProperty("nativeReturn").GetInt32() != 0;
            if (moveResult.Moved != expectedMoved || (moveResult.Message ?? "") != moveMessage ||
                !moveData.AsSpan(0, 0x6000).SequenceEqual(expectedMoveData.AsSpan(0, 0x6000)) ||
                !moveRecordsMatch || branchSession.GeneratedFloorNextHandle != moveState.GetProperty("nextHandle").GetUInt16() ||
                moveData[0x4e23] != expectedMoveData[0x4e23] || moveData[0x4e22] != expectedMoveData[0x4e22])
                throw new InvalidDataException($"C2 alternate-seed seventh level-six action{action} after north/north/north/east/south/south differs from native: moved={moveResult.Moved}/{expectedMoved}, position=({moveData[0x4e23]},{moveData[0x4e22]})/({expectedMoveData[0x4e23]},{expectedMoveData[0x4e22]}), records={branchSession.World.Player.Items.Count}/{expectedMoveRecords.Count} match={moveRecordsMatch}, message='{moveResult.Message}'/'{moveMessage}'.");
            matchedSeventhMoves++;
        }
        string eighthMovesPath = Path.Combine(rootPath, "episode-2-generated-level6-20261107-north-east-south-south-southwest-eighth-moves-oracle.json.gz");
        byte[] eighthMovesBytes = File.ReadAllBytes(eighthMovesPath);
        if (Convert.ToHexStringLower(SHA256.HashData(eighthMovesBytes)) != "6ec9b841d327dada8c08a10e0a45eac5cfbf8c7c999c5d84b7a11c5fc20a2829")
            throw new InvalidDataException("C2 alternate level-six southwest eighth-moves fixture bytes changed.");
        using var eighthMovesStream = new MemoryStream(eighthMovesBytes);
        using var eighthMovesGzip = new GZipStream(eighthMovesStream, CompressionMode.Decompress);
        using JsonDocument eighthMovesDocument = JsonDocument.Parse(eighthMovesGzip);
        JsonElement eighthMoves = eighthMovesDocument.RootElement;
        if (eighthMoves.GetProperty("resultSha256").GetString() != "601cf246d4d2c7751729478810ae179609b762398db9e666db8a427c545e0dc0" ||
            eighthMoves.GetProperty("parentFixtureSha256").GetString() != Convert.ToHexStringLower(SHA256.HashData(seventhMovesBytes)) ||
            eighthMoves.GetProperty("parentResultSha256").GetString() != seventhMoves.GetProperty("resultSha256").GetString() ||
            eighthMoves.GetProperty("previousActions").GetArrayLength() != 7 || eighthMoves.GetProperty("previousAction").GetUInt16() != 6)
            throw new InvalidDataException("C2 alternate level-six southwest eighth-moves fixture lineage changed.");
        int matchedEighthMoves = 0;
        foreach (JsonElement eighthMove in eighthMoves.GetProperty("cases").EnumerateArray())
        {
            ushort action = eighthMove.GetProperty("action").GetUInt16();
            EpisodeTwoStartSession branchSession = CreateSessionAtLevelSix();
            branchSession.Move(1); branchSession.Move(1); branchSession.Move(1); branchSession.Move(3);
            branchSession.Move(5); branchSession.Move(5); branchSession.Move(6);
            EpisodeTwoMoveResult moveResult = branchSession.Move(action);
            JsonElement moveState = eighthMove.GetProperty("state");
            byte[] moveData = branchSession.World.Player.Data;
            byte[] expectedMoveData = Convert.FromHexString(moveState.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedMoveRecords = ReadAllocations(moveState.GetProperty("allocations"));
            string moveMessage = string.Join("\n", eighthMove.GetProperty("statusDelta").EnumerateArray().Select(call => call[1].GetString()));
            bool moveRecordsMatch = expectedMoveRecords.Count == branchSession.World.Player.Items.Count &&
                expectedMoveRecords.All(pair => branchSession.World.Player.Items.TryGetValue(pair.Key, out byte[]? record) &&
                    record.AsSpan().SequenceEqual(pair.Value));
            bool expectedMoved = eighthMove.GetProperty("nativeReturn").GetInt32() != 0;
            if (moveResult.Moved != expectedMoved || (moveResult.Message ?? "") != moveMessage ||
                !moveData.AsSpan(0, 0x6000).SequenceEqual(expectedMoveData.AsSpan(0, 0x6000)) ||
                !moveRecordsMatch || branchSession.GeneratedFloorNextHandle != moveState.GetProperty("nextHandle").GetUInt16() ||
                moveData[0x4e23] != expectedMoveData[0x4e23] || moveData[0x4e22] != expectedMoveData[0x4e22])
                throw new InvalidDataException($"C2 alternate-seed eighth level-six action{action} after north/north/north/east/south/south/southwest differs from native: moved={moveResult.Moved}/{expectedMoved}, position=({moveData[0x4e23]},{moveData[0x4e22]})/({expectedMoveData[0x4e23]},{expectedMoveData[0x4e22]}), records={branchSession.World.Player.Items.Count}/{expectedMoveRecords.Count} match={moveRecordsMatch}, message='{moveResult.Message}'/'{moveMessage}'.");
            matchedEighthMoves++;
        }
        string ninthMovesPath = Path.Combine(rootPath, "episode-2-generated-level6-20261107-north-east-south-south-southwest-southwest-ninth-moves-oracle.json.gz");
        byte[] ninthMovesBytes = File.ReadAllBytes(ninthMovesPath);
        if (Convert.ToHexStringLower(SHA256.HashData(ninthMovesBytes)) != "414ff686fd6a6f4baf1479b119c7f6b8539e3b1785ded48a8b9a3bc7b62a908e")
            throw new InvalidDataException("C2 alternate level-six southwest ninth-moves fixture bytes changed.");
        using var ninthMovesStream = new MemoryStream(ninthMovesBytes);
        using var ninthMovesGzip = new GZipStream(ninthMovesStream, CompressionMode.Decompress);
        using JsonDocument ninthMovesDocument = JsonDocument.Parse(ninthMovesGzip);
        JsonElement ninthMoves = ninthMovesDocument.RootElement;
        if (ninthMoves.GetProperty("resultSha256").GetString() != "f40aba6d57cf7487cca858f8299dd397fedcba65e27d48a531c7b496576227b8" ||
            ninthMoves.GetProperty("parentFixtureSha256").GetString() != Convert.ToHexStringLower(SHA256.HashData(eighthMovesBytes)) ||
            ninthMoves.GetProperty("parentResultSha256").GetString() != eighthMoves.GetProperty("resultSha256").GetString() ||
            ninthMoves.GetProperty("previousActions").GetArrayLength() != 8 || ninthMoves.GetProperty("previousAction").GetUInt16() != 6)
            throw new InvalidDataException("C2 alternate level-six southwest ninth-moves fixture lineage changed.");
        int matchedNinthMoves = 0;
        foreach (JsonElement ninthMove in ninthMoves.GetProperty("cases").EnumerateArray())
        {
            ushort action = ninthMove.GetProperty("action").GetUInt16();
            EpisodeTwoStartSession branchSession = CreateSessionAtLevelSix();
            branchSession.Move(1); branchSession.Move(1); branchSession.Move(1); branchSession.Move(3);
            branchSession.Move(5); branchSession.Move(5); branchSession.Move(6); branchSession.Move(6);
            EpisodeTwoMoveResult moveResult = branchSession.Move(action);
            JsonElement moveState = ninthMove.GetProperty("state");
            byte[] moveData = branchSession.World.Player.Data;
            byte[] expectedMoveData = Convert.FromHexString(moveState.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedMoveRecords = ReadAllocations(moveState.GetProperty("allocations"));
            string moveMessage = string.Join("\n", ninthMove.GetProperty("statusDelta").EnumerateArray().Select(call => call[1].GetString()));
            bool moveRecordsMatch = expectedMoveRecords.Count == branchSession.World.Player.Items.Count &&
                expectedMoveRecords.All(pair => branchSession.World.Player.Items.TryGetValue(pair.Key, out byte[]? record) &&
                    record.AsSpan().SequenceEqual(pair.Value));
            bool expectedMoved = ninthMove.GetProperty("nativeReturn").GetInt32() != 0;
            if (moveResult.Moved != expectedMoved || (moveResult.Message ?? "") != moveMessage ||
                !moveData.AsSpan(0, 0x6000).SequenceEqual(expectedMoveData.AsSpan(0, 0x6000)) ||
                !moveRecordsMatch || branchSession.GeneratedFloorNextHandle != moveState.GetProperty("nextHandle").GetUInt16() ||
                moveData[0x4e23] != expectedMoveData[0x4e23] || moveData[0x4e22] != expectedMoveData[0x4e22])
                throw new InvalidDataException($"C2 alternate-seed ninth level-six action{action} after north/north/north/east/south/south/southwest/southwest differs from native: moved={moveResult.Moved}/{expectedMoved}, position=({moveData[0x4e23]},{moveData[0x4e22]})/({expectedMoveData[0x4e23]},{expectedMoveData[0x4e22]}), records={branchSession.World.Player.Items.Count}/{expectedMoveRecords.Count} match={moveRecordsMatch}, message='{moveResult.Message}'/'{moveMessage}'.");
            matchedNinthMoves++;
        }
        string tenthMovesPath = Path.Combine(rootPath, "episode-2-generated-level6-20261107-north-east-south-south-southwest-southwest-southwest-tenth-moves-oracle.json.gz");
        byte[] tenthMovesBytes = File.ReadAllBytes(tenthMovesPath);
        if (Convert.ToHexStringLower(SHA256.HashData(tenthMovesBytes)) != "832643915d64f74a9722b9b22d4e4beee4f87872fc3920d4111990a3a5871761")
            throw new InvalidDataException("C2 alternate level-six southwest tenth-moves fixture bytes changed.");
        using var tenthMovesStream = new MemoryStream(tenthMovesBytes);
        using var tenthMovesGzip = new GZipStream(tenthMovesStream, CompressionMode.Decompress);
        using JsonDocument tenthMovesDocument = JsonDocument.Parse(tenthMovesGzip);
        JsonElement tenthMoves = tenthMovesDocument.RootElement;
        if (tenthMoves.GetProperty("resultSha256").GetString() != "604beec340c65403925049470235eb1833f70d3b15eddeff8403aa02b6c142b9" ||
            tenthMoves.GetProperty("parentFixtureSha256").GetString() != Convert.ToHexStringLower(SHA256.HashData(ninthMovesBytes)) ||
            tenthMoves.GetProperty("parentResultSha256").GetString() != ninthMoves.GetProperty("resultSha256").GetString() ||
            tenthMoves.GetProperty("previousActions").GetArrayLength() != 9 || tenthMoves.GetProperty("previousAction").GetUInt16() != 6)
            throw new InvalidDataException("C2 alternate level-six southwest tenth-moves fixture lineage changed.");
        int matchedTenthMoves = 0;
        foreach (JsonElement tenthMove in tenthMoves.GetProperty("cases").EnumerateArray())
        {
            ushort action = tenthMove.GetProperty("action").GetUInt16();
            EpisodeTwoStartSession branchSession = CreateSessionAtLevelSix();
            branchSession.Move(1); branchSession.Move(1); branchSession.Move(1); branchSession.Move(3);
            branchSession.Move(5); branchSession.Move(5); branchSession.Move(6); branchSession.Move(6); branchSession.Move(6);
            EpisodeTwoMoveResult moveResult = branchSession.Move(action);
            JsonElement moveState = tenthMove.GetProperty("state");
            byte[] moveData = branchSession.World.Player.Data;
            byte[] expectedMoveData = Convert.FromHexString(moveState.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedMoveRecords = ReadAllocations(moveState.GetProperty("allocations"));
            string moveMessage = string.Join("\n", tenthMove.GetProperty("statusDelta").EnumerateArray().Select(call => call[1].GetString()));
            bool moveRecordsMatch = expectedMoveRecords.Count == branchSession.World.Player.Items.Count &&
                expectedMoveRecords.All(pair => branchSession.World.Player.Items.TryGetValue(pair.Key, out byte[]? record) &&
                    record.AsSpan().SequenceEqual(pair.Value));
            bool expectedMoved = tenthMove.GetProperty("nativeReturn").GetInt32() != 0;
            if (moveResult.Moved != expectedMoved || (moveResult.Message ?? "") != moveMessage ||
                !moveData.AsSpan(0, 0x6000).SequenceEqual(expectedMoveData.AsSpan(0, 0x6000)) ||
                !moveRecordsMatch || branchSession.GeneratedFloorNextHandle != moveState.GetProperty("nextHandle").GetUInt16() ||
                moveData[0x4e23] != expectedMoveData[0x4e23] || moveData[0x4e22] != expectedMoveData[0x4e22])
                throw new InvalidDataException($"C2 alternate-seed tenth level-six action{action} after north/north/north/east/south/south/southwest/southwest/southwest differs from native: moved={moveResult.Moved}/{expectedMoved}, position=({moveData[0x4e23]},{moveData[0x4e22]})/({expectedMoveData[0x4e23]},{expectedMoveData[0x4e22]}), records={branchSession.World.Player.Items.Count}/{expectedMoveRecords.Count} match={moveRecordsMatch}, message='{moveResult.Message}'/'{moveMessage}'.");
            matchedTenthMoves++;
        }
        Console.WriteLine($"PASS C2 alternate level-five seed route: 36 actions, eight stair-tile directions, descent and all {matchedFirstMoves + matchedSecondMoves + matchedThirdMoves + matchedFourthMoves + matchedFifthMoves + matchedSixthMoves + matchedSeventhMoves + matchedEighthMoves + matchedNinthMoves + matchedTenthMoves} captured level-six frontier directions match native gameplay data, position, logical records and allocator.");
    }

    static void CheckLevelFiveSeedCorridorAlt43Search(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-generated-level-seed-search-corridor-alt43-search-20261029-oracle.json.gz"));
        byte[] bytes = File.ReadAllBytes(path);
        if (image.Sha256 != SourceHash || Convert.ToHexStringLower(SHA256.HashData(bytes)) != "f015c65ed6d6c5ccdac435ea490daa4ce159ee451bc4fa739ba3f43f183672ba")
            throw new InvalidDataException("C2 level-five alt43 Search fixture bytes changed.");
        using var file = new MemoryStream(bytes); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        if (root.GetProperty("resultSha256").GetString() != "2e3c6a86408413a3cd76eb1fc99535985a03654c499ba47cc9d18f6470faf27f" ||
            root.GetProperty("parentFixtureSha256").GetString() != "ee273d77872ad2f55582b6a43abd6ddf74ffd5ba013867b04630dfdd321bee57" ||
            root.GetProperty("parentResultSha256").GetString() != "61b946efd1a5d450c3abdb2eb8291399c85fb567e0ae3d02851c384a126ec6c0")
            throw new InvalidDataException("C2 level-five alt43 Search fixture lineage changed.");
        JsonElement source = root.GetProperty("input"); byte[] data = Convert.FromHexString(source.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> records = ReadAllocations(source.GetProperty("allocations"));
        var mapObjects = new Dictionary<byte, byte[]>(); var objectHandles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(data, 0x4A66 + index * 2);
            if (handle != 0 && records.TryGetValue(handle, out byte[]? record))
            { mapObjects.Add((byte)index, record); objectHandles.Add((byte)index, handle); }
        }
        var world = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4EF0), records),
            (short)ItemStore.Word(data, 0x0388), (short)ItemStore.Word(data, 0x038A),
            new(data[0x4E23], data[0x4E22]), mapObjects, objectHandles);
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false,
            showPartOneStory: false, movementAllowed: true, generatedFloorNextHandle: source.GetProperty("nextHandle").GetUInt16());
        EpisodeTwoMoveResult actual = session.Move(42); JsonElement expected = root.GetProperty("result");
        byte[] expectedData = Convert.FromHexString(expected.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> expectedRecords = ReadAllocations(expected.GetProperty("allocations"));
        bool recordsMatch = expectedRecords.Count == session.World.Player.Items.Count && expectedRecords.All(pair =>
            session.World.Player.Items.TryGetValue(pair.Key, out byte[]? record) && record.AsSpan().SequenceEqual(pair.Value));
        byte[] actualData = session.World.Player.Data;
        bool globalDataMatches = actualData.AsSpan(0x7000, 0x3E8C).SequenceEqual(expectedData.AsSpan(0x7000, 0x3E8C)) &&
            actualData.AsSpan(0xB000, 0x2000).SequenceEqual(expectedData.AsSpan(0xB000, 0x2000));
        string expectedMessage = string.Join("\n", expected.GetProperty("statusCalls").EnumerateArray().Select(call => call[1].GetString()));
        if (!actual.Moved || (actual.Message ?? "") != expectedMessage ||
            !actualData.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) || !globalDataMatches ||
            !recordsMatch || session.GeneratedFloorNextHandle != expected.GetProperty("nextHandle").GetUInt16())
            throw new InvalidDataException($"C2 level-five alt43 Search differs from native: moved={actual.Moved}, message='{actual.Message}', expected='{expectedMessage}', global={globalDataMatches}, records={session.World.Player.Items.Count}/{expectedRecords.Count} match={recordsMatch}.");
        Console.WriteLine("PASS C2 level-five alt43 Search: native Search, scheduler, map/RNG and complete heap match.");
    }

    static void CheckLevelFiveSeedCorridorSearch(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-generated-level-seed-search-corridor5-20261029-oracle.json.gz"));
        byte[] bytes = File.ReadAllBytes(path);
        if (image.Sha256 != SourceHash || Convert.ToHexStringLower(SHA256.HashData(bytes)) != "06f630040523d02fc73ab467ce59ca53c1c109f3039a9cddafd311027b6172f1")
            throw new InvalidDataException("C2 level-five corridor Search fixture bytes changed.");
        using var file = new MemoryStream(bytes); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        if (root.GetProperty("resultSha256").GetString() != "f25863d2ba74771765165473b76c4461fed7d5ae9f0fd89ab98aed13c110a17d" ||
            root.GetProperty("parentFixtureSha256").GetString() != "3f9e2384d8effd3388525b4bb7a099237183daa1bd46e5ae4f6654bf99aa7b88" ||
            root.GetProperty("parentResultSha256").GetString() != "4645f8266d513a99c2c5e94c639f7e531833c6e7312df22423e01b9e051ba01f")
            throw new InvalidDataException("C2 level-five corridor Search fixture lineage changed.");
        JsonElement source = root.GetProperty("input"); byte[] data = Convert.FromHexString(source.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> records = ReadAllocations(source.GetProperty("allocations"));
        var mapObjects = new Dictionary<byte, byte[]>(); var objectHandles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(data, 0x4A66 + index * 2);
            if (handle != 0 && records.TryGetValue(handle, out byte[]? record))
            { mapObjects.Add((byte)index, record); objectHandles.Add((byte)index, handle); }
        }
        var world = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4EF0), records),
            (short)ItemStore.Word(data, 0x0388), (short)ItemStore.Word(data, 0x038A),
            new(data[0x4E23], data[0x4E22]), mapObjects, objectHandles);
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false,
            showPartOneStory: false, movementAllowed: true, generatedFloorNextHandle: source.GetProperty("nextHandle").GetUInt16());
        EpisodeTwoMoveResult actual = session.Move(42); JsonElement expected = root.GetProperty("result");
        byte[] expectedData = Convert.FromHexString(expected.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> expectedRecords = ReadAllocations(expected.GetProperty("allocations"));
        bool recordsMatch = expectedRecords.Count == session.World.Player.Items.Count && expectedRecords.All(pair =>
            session.World.Player.Items.TryGetValue(pair.Key, out byte[]? record) && record.AsSpan().SequenceEqual(pair.Value));
        byte[] actualData = session.World.Player.Data;
        bool globalDataMatches = actualData.AsSpan(0x7000, 0x3E8C).SequenceEqual(expectedData.AsSpan(0x7000, 0x3E8C)) &&
            actualData.AsSpan(0xB000, 0x2000).SequenceEqual(expectedData.AsSpan(0xB000, 0x2000));
        string expectedMessage = string.Join("\n", expected.GetProperty("statusCalls").EnumerateArray().Select(call => call[1].GetString()));
        if (!actual.Moved || (actual.Message ?? "") != expectedMessage ||
            !actualData.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) || !globalDataMatches ||
            !recordsMatch || session.GeneratedFloorNextHandle != expected.GetProperty("nextHandle").GetUInt16())
            throw new InvalidDataException($"C2 level-five corridor Search differs from native: moved={actual.Moved}, message='{actual.Message}', expected='{expectedMessage}', global={globalDataMatches}, records={session.World.Player.Items.Count}/{expectedRecords.Count} match={recordsMatch}.");
        Console.WriteLine("PASS C2 level-five corridor Search: native dead-end scan, scheduler, map/RNG and complete heap match.");

        string repeatsPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-generated-level-seed-search-corridor5-repeats-20261029-oracle.json.gz"));
        byte[] repeatsBytes = File.ReadAllBytes(repeatsPath);
        if (Convert.ToHexStringLower(SHA256.HashData(repeatsBytes)) != "733bcb112e53699e1e94817d8fb66247eb177fb6c8fa958418d1c4b3ff4663be")
            throw new InvalidDataException("C2 level-five repeated corridor Search fixture bytes changed.");
        using var repeatsFile = new MemoryStream(repeatsBytes); using var repeatsGzip = new GZipStream(repeatsFile, CompressionMode.Decompress);
        using JsonDocument repeatsFixture = JsonDocument.Parse(repeatsGzip); JsonElement repeatsRoot = repeatsFixture.RootElement;
        if (repeatsRoot.GetProperty("resultSha256").GetString() != "0d5f1af9e719dd3451801a7e1313cb8d49c71a56f35a4a90987a83ad61d19fa6" ||
            repeatsRoot.GetProperty("parentFixtureSha256").GetString() != "06f630040523d02fc73ab467ce59ca53c1c109f3039a9cddafd311027b6172f1" ||
            repeatsRoot.GetProperty("parentResultSha256").GetString() != "f25863d2ba74771765165473b76c4461fed7d5ae9f0fd89ab98aed13c110a17d")
            throw new InvalidDataException("C2 level-five repeated corridor Search fixture lineage changed.");
        foreach (JsonElement search in repeatsRoot.GetProperty("searches").EnumerateArray())
        {
            EpisodeTwoMoveResult repeated = session.Move(42); JsonElement expectedSearch = search.GetProperty("state");
            byte[] searchData = Convert.FromHexString(expectedSearch.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> searchRecords = ReadAllocations(expectedSearch.GetProperty("allocations"));
            bool searchRecordsMatch = searchRecords.Count == session.World.Player.Items.Count && searchRecords.All(pair =>
                session.World.Player.Items.TryGetValue(pair.Key, out byte[]? record) && record.AsSpan().SequenceEqual(pair.Value));
            byte[] actualSearchData = session.World.Player.Data;
            bool searchGlobalsMatch = actualSearchData.AsSpan(0x7000, 0x3E8C).SequenceEqual(searchData.AsSpan(0x7000, 0x3E8C)) &&
                actualSearchData.AsSpan(0xB000, 0x2000).SequenceEqual(searchData.AsSpan(0xB000, 0x2000));
            string searchMessage = string.Join("\n", search.GetProperty("statusCalls").EnumerateArray().Select(call => call[1].GetString()));
            if (!repeated.Moved || (repeated.Message ?? "") != searchMessage ||
                !actualSearchData.AsSpan(0, 0x6000).SequenceEqual(searchData.AsSpan(0, 0x6000)) || !searchGlobalsMatch ||
                !searchRecordsMatch || session.GeneratedFloorNextHandle != expectedSearch.GetProperty("nextHandle").GetUInt16())
                throw new InvalidDataException($"C2 level-five repeated corridor Search {search.GetProperty("repeat").GetInt32()} differs from native: message='{repeated.Message}', expected='{searchMessage}', globals={searchGlobalsMatch}, records={session.World.Player.Items.Count}/{searchRecords.Count} match={searchRecordsMatch}.");
        }
        Console.WriteLine("PASS C2 level-five corridor Search continuation: five native repeats match the full gameplay and heap state.");
    }

    static void CheckLevelFiveSeedCorridorAlt194Search(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-generated-level-seed-search-corridor-alt194-search-20261101-oracle.json.gz"));
        byte[] bytes = File.ReadAllBytes(path);
        if (image.Sha256 != SourceHash || Convert.ToHexStringLower(SHA256.HashData(bytes)) != "88cee9a4eb8916c6afddbeb846becbc71c476c4c1ecc5ecb2c4ee28eaab9e1f2")
            throw new InvalidDataException("C2 level-five alt194 Search fixture bytes changed.");
        using var file = new MemoryStream(bytes); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        if (root.GetProperty("resultSha256").GetString() != "34fb366d466c9fe34db12acf3d12fd07c832c47ecaf26dab95a1aa59364b56dc" ||
            root.GetProperty("parentFixtureSha256").GetString() != "2198386f3bfa50504171ef75f89bc85fca22eea3564b67309c07b27029802a7f" ||
            root.GetProperty("parentResultSha256").GetString() != "ae0a450ccde22e9dfeeb5b9cbd417461273d9ebbbc49e9297d43871aedb8336b")
            throw new InvalidDataException("C2 level-five alt194 Search fixture lineage changed.");
        JsonElement input = root.GetProperty("input"); byte[] data = Convert.FromHexString(input.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> records = ReadAllocations(input.GetProperty("allocations"));
        var mapObjects = new Dictionary<byte, byte[]>(); var objectHandles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(data, 0x4A66 + index * 2);
            if (handle != 0 && records.TryGetValue(handle, out byte[]? record))
            { mapObjects.Add((byte)index, record); objectHandles.Add((byte)index, handle); }
        }
        var world = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4EF0), records),
            (short)ItemStore.Word(data, 0x0388), (short)ItemStore.Word(data, 0x038A),
            new(data[0x4E23], data[0x4E22]), mapObjects, objectHandles);
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false,
            movementAllowed: true, generatedFloorNextHandle: input.GetProperty("nextHandle").GetUInt16());
        EpisodeTwoMoveResult actual = session.Move(42); JsonElement expected = root.GetProperty("result");
        byte[] expectedData = Convert.FromHexString(expected.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> expectedRecords = ReadAllocations(expected.GetProperty("allocations"));
        byte[] actualData = session.World.Player.Data;
        bool recordsMatch = expectedRecords.Count == session.World.Player.Items.Count && expectedRecords.All(pair =>
            session.World.Player.Items.TryGetValue(pair.Key, out byte[]? record) && record.AsSpan().SequenceEqual(pair.Value));
        bool globalsMatch = actualData.AsSpan(0x7000, 0x3E8C).SequenceEqual(expectedData.AsSpan(0x7000, 0x3E8C)) &&
            actualData.AsSpan(0xB000, 0x2000).SequenceEqual(expectedData.AsSpan(0xB000, 0x2000));
        string expectedMessage = string.Join("\n", expected.GetProperty("statusCalls").EnumerateArray().Select(call => call[1].GetString()));
        if (!actual.Moved || (actual.Message ?? "") != expectedMessage ||
            !actualData.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) || !globalsMatch || !recordsMatch ||
            session.GeneratedFloorNextHandle != expected.GetProperty("nextHandle").GetUInt16())
            throw new InvalidDataException($"C2 level-five alt194 Search differs from native: moved={actual.Moved}, message='{actual.Message}', globals={globalsMatch}, records={session.World.Player.Items.Count}/{expectedRecords.Count} match={recordsMatch}.");

        byte[] guardedData = data.ToArray();
        Dictionary<ushort, byte[]> guardedRecords = records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        ItemStore.Put(guardedRecords[ItemStore.Word(guardedData, 0x040c)], 6, 33);
        byte[] guardedBefore = guardedData.ToArray();
        Dictionary<ushort, byte[]> guardedHeapBefore = guardedRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        var guardedMapObjects = new Dictionary<byte, byte[]>(); var guardedObjectHandles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(guardedData, 0x4A66 + index * 2);
            if (handle != 0 && guardedRecords.TryGetValue(handle, out byte[]? record))
            { guardedMapObjects.Add((byte)index, record); guardedObjectHandles.Add((byte)index, handle); }
        }
        var guardedWorld = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(guardedData, ItemStore.Word(guardedData, 0x4EF0), guardedRecords),
            (short)ItemStore.Word(guardedData, 0x0388), (short)ItemStore.Word(guardedData, 0x038A),
            new(guardedData[0x4E23], guardedData[0x4E22]), guardedMapObjects, guardedObjectHandles);
        var guardedSession = new EpisodeTwoStartSession(image, guardedWorld, importedPartOne: false, showPartOneStory: false,
            movementAllowed: true, generatedFloorNextHandle: input.GetProperty("nextHandle").GetUInt16());
        try
        {
            guardedSession.Move(42);
            throw new InvalidDataException("C2 level-five Search accepted an unsupported timed-damage callback.");
        }
        catch (NotSupportedException exception) when (exception.Message.Contains("timed effect needs additional effect integration", StringComparison.Ordinal)) { }
        if (!guardedSession.World.Player.Data.AsSpan().SequenceEqual(guardedBefore) || guardedHeapBefore.Any(pair =>
                !guardedSession.World.Player.Items.TryGetValue(pair.Key, out byte[]? record) || !record.AsSpan().SequenceEqual(pair.Value)))
            throw new InvalidDataException("C2 level-five Search mutated the source before refusing an unsupported timed-damage callback.");
        Console.WriteLine("PASS C2 level-five alt194 Search: day-boundary poison ticks and Slow timer decrement match native; unsupported timed effects refuse unchanged.");
    }

    static void CheckLevelFiveSeedFrontier(NeImage image, string ordinal, string fixtureHash, string fixtureResultHash,
        string parentFixtureHash, string parentResultHash, int[] routeActions, string captureDate = "20261028")
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            $"CastleOfTheWinds/evidence/ghidra/episode-2-generated-level-seed-{ordinal}-{captureDate}-oracle.json.gz"));
        byte[] bytes = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(bytes)) != fixtureHash)
            throw new InvalidDataException($"C2 independent level-five {ordinal}-action fixture bytes changed.");
        using var file = new MemoryStream(bytes); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument oracle = JsonDocument.Parse(gzip); JsonElement root = oracle.RootElement;
        if (image.Sha256 != "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e" ||
            root.GetProperty("resultSha256").GetString() != fixtureResultHash ||
            root.GetProperty("parentFixtureSha256").GetString() != parentFixtureHash ||
            root.GetProperty("parentResultSha256").GetString() != parentResultHash)
            throw new InvalidDataException($"C2 independent level-five {ordinal}-action fixture lineage changed.");
        JsonElement route = root.GetProperty("route");
        if (!routeActions.Select((action, index) => route.GetProperty($"action{index + 13}").GetInt32() == action).All(match => match))
            throw new InvalidDataException($"C2 independent level-five {ordinal}-action route changed.");
        JsonElement source = route.GetProperty("source"); byte[] sourceData = Convert.FromHexString(source.GetProperty("dataSegment").GetString()!);
        var sourceRecords = ReadAllocations(source.GetProperty("allocations"));
        foreach (JsonElement trace in root.GetProperty("branches").EnumerateArray())
        {
            byte[] data = sourceData.ToArray(); var records = sourceRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            var mapObjects = new Dictionary<byte, byte[]>(); var objectHandles = new Dictionary<byte, ushort>();
            for (int index = 1; index <= byte.MaxValue; index++)
            {
                ushort handle = ItemStore.Word(data, 0x4a66 + index * 2);
                if (handle != 0 && records.TryGetValue(handle, out byte[]? record))
                {
                    mapObjects.Add((byte)index, record); objectHandles.Add((byte)index, handle);
                }
            }
            var world = new RecoveredEpisodeTwoStartWorld(
                new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4ef0), records),
                (short)ItemStore.Word(data, 0x0388), (short)ItemStore.Word(data, 0x038a),
                new(data[0x4e23], data[0x4e22]), mapObjects, objectHandles);
            var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false,
                movementAllowed: true, generatedFloorNextHandle: source.GetProperty("nextHandle").GetUInt16());
            ushort action = trace.GetProperty("action").GetUInt16();
            byte[] beforeMoveData = session.World.Player.Data.ToArray();
            Dictionary<ushort, byte[]> beforeMoveRecords = session.World.Player.Items.ToDictionary(pair => pair.Key,
                pair => pair.Value.ToArray());
            ushort? beforeMoveNextHandle = session.GeneratedFloorNextHandle;
            EpisodeTwoMoveResult result;
            try { result = session.Move(action); }
            catch (NotSupportedException exception) when (exception.Message ==
                "C2 movement into a later calendar month is not recovered.")
            {
                if (ordinal is not ("search-corridor-alt203-frontier" or "search-corridor-alt204-frontier") ||
                    trace.GetProperty("nativeReturn").GetInt32() == 0 ||
                    !session.World.Player.Data.AsSpan().SequenceEqual(beforeMoveData) ||
                    session.World.Player.Items.Count != beforeMoveRecords.Count || beforeMoveRecords.Any(pair =>
                        !session.World.Player.Items.TryGetValue(pair.Key, out byte[]? actual) || !actual.AsSpan().SequenceEqual(pair.Value)) ||
                    session.GeneratedFloorNextHandle != beforeMoveNextHandle)
                    throw new InvalidDataException($"C2 independent level-five {ordinal} action{action} month-boundary refusal was unexpected or mutated state.", exception);
                continue;
            }
            byte[] actualData = session.World.Player.Data;
            bool usesNativeStackScratch = ordinal is "search-corridor-alt244-frontier" or "search-corridor-alt243-frontier" or "search-corridor-alt242-frontier" or "search-corridor-alt241-frontier" or "search-entry-frontier" or "search-east-frontier" or "search-southeast-frontier" or "search-southeast2-frontier" or "search-southeast3-frontier" or "search-southeast4-frontier" or "search-southeast5-frontier" or "search-north-frontier" or "search-north2-frontier" or "search-north3-frontier" or "search-north4-frontier" or "search-north5-frontier" or "search-north6-frontier" or "search-north7-frontier" or "search-north8-frontier" or "search-room-frontier" or "search-room-east-frontier" or "search-room-south-frontier" or "search-room-east2-frontier" or "search-room-east3-frontier" or "search-room-east4-frontier" or "search-room-east5-frontier" or "search-room-east6-frontier" or "search-room-east7-frontier" or "search-room-east8-frontier" or "search-room-east9-frontier" or "search-room-east10-frontier" or "search-room-northeast-frontier" or "search-room-east11-frontier" or "search-corridor1-frontier" or "search-corridor2-frontier" or "search-corridor3-frontier" or "search-corridor4-frontier" or "search-corridor5-frontier" or "search-corridor-south-frontier" or "search-corridor-south2-frontier" or "search-corridor-southwest3-frontier" or "search-corridor-southwest3-approach-frontier" or "search-corridor-alt-frontier" or "search-corridor-alt2-frontier" or "search-corridor-alt3-frontier" or "search-corridor-alt4-frontier" or "search-corridor-alt5-frontier" or "search-corridor-alt6-frontier" or "search-corridor-alt7-frontier" or "search-corridor-alt8-frontier" or "search-corridor-alt9-frontier" or "search-corridor-alt10-frontier" or "search-corridor-alt11-frontier" or "search-corridor-alt12-frontier" or "search-corridor-alt13-frontier" or "search-corridor-alt14-frontier" or "search-corridor-alt15-frontier" or "search-corridor-alt16-frontier" or "search-corridor-alt17-frontier" or "search-corridor-alt18-frontier" or "search-corridor-alt19-frontier" or "search-corridor-alt20-frontier" or "search-corridor-alt21-frontier" or "search-corridor-alt22-frontier" or "search-corridor-alt23-frontier" or "search-corridor-alt24-frontier" or "search-corridor-alt25-frontier" or "search-corridor-alt26-frontier" or "search-corridor-alt27-frontier" or "search-corridor-alt28-frontier" or "search-corridor-alt29-frontier" or "search-corridor-alt30-frontier" or "search-corridor-alt31-frontier" or "search-corridor-alt32-frontier" or "search-corridor-alt33-frontier" or "search-corridor-alt34-frontier" or "search-corridor-alt35-frontier" or "search-corridor-alt36-frontier" or "search-corridor-alt37-frontier" or "search-corridor-alt38-frontier" or "search-corridor-alt39-frontier" or "search-corridor-alt40-frontier" or "search-corridor-alt41-frontier" or "search-corridor-alt42-frontier" or "search-corridor-alt43-frontier" or "search-corridor-alt44-frontier" or "search-corridor-alt45-frontier" or "search-corridor-alt46-frontier" or "search-corridor-alt47-frontier" or "search-corridor-alt48-frontier" or "search-corridor-alt49-frontier" or "search-corridor-alt50-frontier" or "search-corridor-alt51-frontier" or "search-corridor-alt52-frontier" or "search-corridor-alt53-frontier" or "search-corridor-alt54-frontier" or "search-corridor-alt55-frontier" or "search-corridor-alt56-frontier" or "search-corridor-alt57-frontier" or "search-corridor-alt58-frontier" or "search-corridor-alt59-frontier" or "search-corridor-alt60-frontier" or "search-corridor-alt61-frontier" or "search-corridor-alt62-frontier" or "search-corridor-alt63-frontier" or "search-corridor-alt64-frontier" or "search-corridor-alt65-frontier" or "search-corridor-alt66-frontier" or "search-corridor-alt67-frontier" or "search-corridor-alt68-frontier" or "search-corridor-alt69-frontier" or "search-corridor-alt70-frontier" or "search-corridor-alt71-frontier" or "search-corridor-alt72-frontier" or "search-corridor-alt73-frontier" or "search-corridor-alt74-frontier" or "search-corridor-alt75-frontier" or "search-corridor-alt76-frontier" or "search-corridor-alt77-frontier" or "search-corridor-alt78-frontier" or "search-corridor-alt79-frontier" or "search-corridor-alt80-frontier" or "search-corridor-alt81-frontier" or "search-corridor-alt82-frontier" or "search-corridor-alt83-frontier" or "search-corridor-alt84-frontier" or "search-corridor-alt85-frontier" or "search-corridor-alt86-frontier" or "search-corridor-alt87-frontier" or "search-corridor-alt88-frontier" or "search-corridor-alt89-frontier" or "search-corridor-alt90-frontier" or "search-corridor-alt91-frontier" or "search-corridor-alt92-frontier" or "search-corridor-alt93-frontier" or "search-corridor-alt94-frontier" or "search-corridor-alt95-frontier" or "search-corridor-alt96-frontier" or "search-corridor-alt97-frontier" or "search-corridor-alt98-frontier" or "search-corridor-alt99-frontier" or "search-corridor-alt100-frontier" or "search-corridor-alt101-frontier" or "search-corridor-alt102-frontier" or "search-corridor-alt103-frontier" or "search-corridor-alt104-frontier" or "search-corridor-alt105-frontier" or "search-corridor-alt106-frontier" or "search-corridor-alt107-frontier" or "search-corridor-alt108-frontier" or "search-corridor-alt109-frontier" or "search-corridor-alt110-frontier" or "search-corridor-alt111-frontier" or "search-corridor-alt112-frontier" or "search-corridor-alt113-frontier" or "search-corridor-alt114-frontier" or "search-corridor-alt115-frontier" or "search-corridor-alt116-frontier" or "search-corridor-alt117-frontier" or "search-corridor-alt118-frontier" or "search-corridor-alt119-frontier" or "search-corridor-alt120-frontier" or "search-corridor-alt121-frontier" or "search-corridor-alt122-frontier" or "search-corridor-alt123-frontier" or "search-corridor-alt124-frontier" or "search-corridor-alt125-frontier" or "search-corridor-alt126-frontier" or "search-corridor-alt127-frontier" or "search-corridor-alt128-frontier" or "search-corridor-alt129-frontier" or "search-corridor-alt130-frontier" or "search-corridor-alt131-frontier" or "search-corridor-alt132-frontier" or "search-corridor-alt133-frontier" or "search-corridor-alt134-frontier" or "search-corridor-alt135-frontier" or "search-corridor-alt136-frontier" or "search-corridor-alt137-frontier" or "search-corridor-alt138-frontier" or "search-corridor-alt139-frontier" or "search-corridor-alt140-frontier" or "search-corridor-alt141-frontier" or "search-corridor-alt142-frontier" or "search-corridor-alt143-frontier" or "search-corridor-alt144-frontier" or "search-corridor-alt145-frontier" or "search-corridor-alt146-frontier" or "search-corridor-alt147-frontier" or "search-corridor-alt148-frontier" or "search-corridor-alt149-frontier" or "search-corridor-alt150-frontier" or "search-corridor-alt151-frontier" or "search-corridor-alt152-frontier" or "search-corridor-alt153-frontier" or "search-corridor-alt154-frontier" or "search-corridor-alt155-frontier" or "search-corridor-alt156-frontier" or "search-corridor-alt157-frontier" or "search-corridor-alt158-frontier" or "search-corridor-alt159-frontier" or "search-corridor-alt160-frontier" or "search-corridor-alt161-frontier" or "search-corridor-alt162-frontier" or "search-corridor-alt163-frontier" or "search-corridor-alt164-frontier" or "search-corridor-alt165-frontier" or "search-corridor-alt166-frontier" or "search-corridor-alt167-frontier" or "search-corridor-alt168-frontier" or "search-corridor-alt169-frontier" or "search-corridor-alt170-frontier" or "search-corridor-alt171-frontier" or "search-corridor-alt172-frontier" or "search-corridor-alt173-frontier" or "search-corridor-alt174-frontier" or "search-corridor-alt175-frontier" or "search-corridor-alt176-frontier" or "search-corridor-alt177-frontier" or "search-corridor-alt178-frontier" or "search-corridor-alt179-frontier" or "search-corridor-alt180-frontier" or "search-corridor-alt181-frontier" or "search-corridor-alt182-frontier" or "search-corridor-alt183-frontier" or "search-corridor-alt184-frontier" or "search-corridor-alt185-frontier" or "search-corridor-alt186-frontier" or "search-corridor-alt187-frontier" or "search-corridor-alt188-frontier" or "search-corridor-alt189-frontier" or "search-corridor-alt190-frontier" or "search-corridor-alt191-frontier" or "search-corridor-alt192-frontier" or "search-corridor-alt193-frontier" or "search-corridor-alt194-frontier" or "search-corridor-alt195-frontier" or "search-corridor-alt196-frontier" or "search-corridor-alt197-frontier" or "search-corridor-alt198-frontier" or "search-corridor-alt199-frontier" or "search-corridor-alt200-frontier" or "search-corridor-alt201-frontier" or "search-corridor-alt202-frontier" or "search-corridor-alt203-frontier" or "search-corridor-alt204-frontier" or "search-corridor-alt205-frontier" or "search-corridor-alt206-frontier" or "search-corridor-alt207-frontier" or "search-corridor-alt208-frontier" or "search-corridor-alt209-frontier" or "search-corridor-alt210-frontier" or "search-corridor-alt211-frontier" or "search-corridor-alt212-frontier" or "search-corridor-alt213-frontier" or "search-corridor-alt240-frontier" or "search-corridor-alt239-frontier" or "search-corridor-alt238-frontier" or "search-corridor-alt237-frontier" or "search-corridor-alt236-frontier" or "search-corridor-alt235-frontier" or "search-corridor-alt234-frontier" or "search-corridor-alt233-frontier" or "search-corridor-alt232-frontier" or "search-corridor-alt231-frontier" or "search-corridor-alt230-frontier" or "search-corridor-alt229-frontier" or "search-corridor-alt228-frontier" or "search-corridor-alt227-frontier" or "search-corridor-alt226-frontier" or "search-corridor-alt225-frontier" or "search-corridor-alt224-frontier" or "search-corridor-alt223-frontier" or "search-corridor-alt222-frontier" or "search-corridor-alt221-frontier" or "search-corridor-alt220-frontier" or "search-corridor-alt219-frontier" or "search-corridor-alt218-frontier" or "search-corridor-alt217-frontier" or "search-corridor-alt216-frontier" or "search-corridor-alt215-frontier" or "search-corridor-alt214-frontier" or "search-corridor-alt197-frontier" or "search-corridor-alt196-frontier";
                        int minimumStackPointer = ordinal is "search-corridor-alt244-frontier" or "search-corridor-alt243-frontier" or "search-corridor-alt242-frontier" or "search-corridor-alt241-frontier" or "search-corridor-south2-frontier" or "search-corridor-southwest3-frontier" or "search-corridor-southwest3-approach-frontier" or "search-corridor-alt-frontier" or "search-corridor-alt2-frontier" or "search-corridor-alt3-frontier" or "search-corridor-alt4-frontier" or "search-corridor-alt5-frontier" or "search-corridor-alt6-frontier" or "search-corridor-alt7-frontier" or "search-corridor-alt8-frontier" or "search-corridor-alt9-frontier" or "search-corridor-alt10-frontier" or "search-corridor-alt11-frontier" or "search-corridor-alt12-frontier" or "search-corridor-alt13-frontier" or "search-corridor-alt14-frontier" or "search-corridor-alt15-frontier" or "search-corridor-alt16-frontier" or "search-corridor-alt17-frontier" or "search-corridor-alt18-frontier" or "search-corridor-alt19-frontier" or "search-corridor-alt20-frontier" or "search-corridor-alt21-frontier" or "search-corridor-alt22-frontier" or "search-corridor-alt23-frontier" or "search-corridor-alt24-frontier" or "search-corridor-alt25-frontier" or "search-corridor-alt26-frontier" or "search-corridor-alt27-frontier" or "search-corridor-alt28-frontier" or "search-corridor-alt29-frontier" or "search-corridor-alt30-frontier" or "search-corridor-alt31-frontier" or "search-corridor-alt32-frontier" or "search-corridor-alt33-frontier" or "search-corridor-alt34-frontier" or "search-corridor-alt35-frontier" or "search-corridor-alt36-frontier" or "search-corridor-alt37-frontier" or "search-corridor-alt38-frontier" or "search-corridor-alt39-frontier" or "search-corridor-alt40-frontier" or "search-corridor-alt41-frontier" or "search-corridor-alt42-frontier" or "search-corridor-alt43-frontier" or "search-corridor-alt44-frontier" or "search-corridor-alt45-frontier" or "search-corridor-alt46-frontier" or "search-corridor-alt47-frontier" or "search-corridor-alt48-frontier" or "search-corridor-alt49-frontier" or "search-corridor-alt50-frontier" or "search-corridor-alt51-frontier" or "search-corridor-alt52-frontier" or "search-corridor-alt53-frontier" or "search-corridor-alt54-frontier" or "search-corridor-alt55-frontier" or "search-corridor-alt56-frontier" or "search-corridor-alt57-frontier" or "search-corridor-alt58-frontier" or "search-corridor-alt59-frontier" or "search-corridor-alt60-frontier" or "search-corridor-alt61-frontier" or "search-corridor-alt62-frontier" or "search-corridor-alt63-frontier" or "search-corridor-alt64-frontier" or "search-corridor-alt65-frontier" or "search-corridor-alt66-frontier" or "search-corridor-alt67-frontier" or "search-corridor-alt68-frontier" or "search-corridor-alt69-frontier" or "search-corridor-alt70-frontier" or "search-corridor-alt71-frontier" or "search-corridor-alt72-frontier" or "search-corridor-alt73-frontier" or "search-corridor-alt74-frontier" or "search-corridor-alt75-frontier" or "search-corridor-alt76-frontier" or "search-corridor-alt77-frontier" or "search-corridor-alt78-frontier" or "search-corridor-alt79-frontier" or "search-corridor-alt80-frontier" or "search-corridor-alt81-frontier" or "search-corridor-alt82-frontier" or "search-corridor-alt83-frontier" or "search-corridor-alt84-frontier" or "search-corridor-alt85-frontier" or "search-corridor-alt86-frontier" or "search-corridor-alt87-frontier" or "search-corridor-alt88-frontier" or "search-corridor-alt89-frontier" or "search-corridor-alt90-frontier" or "search-corridor-alt91-frontier" or "search-corridor-alt92-frontier" or "search-corridor-alt93-frontier" or "search-corridor-alt94-frontier" or "search-corridor-alt95-frontier" or "search-corridor-alt96-frontier" or "search-corridor-alt97-frontier" or "search-corridor-alt98-frontier" or "search-corridor-alt99-frontier" or "search-corridor-alt100-frontier" or "search-corridor-alt101-frontier" or "search-corridor-alt102-frontier" or "search-corridor-alt103-frontier" or "search-corridor-alt104-frontier" or "search-corridor-alt105-frontier" or "search-corridor-alt106-frontier" or "search-corridor-alt107-frontier" or "search-corridor-alt108-frontier" or "search-corridor-alt109-frontier" or "search-corridor-alt110-frontier" or "search-corridor-alt111-frontier" or "search-corridor-alt112-frontier" or "search-corridor-alt113-frontier" or "search-corridor-alt114-frontier" or "search-corridor-alt115-frontier" or "search-corridor-alt116-frontier" or "search-corridor-alt117-frontier" or "search-corridor-alt118-frontier" or "search-corridor-alt119-frontier" or "search-corridor-alt120-frontier" or "search-corridor-alt121-frontier" or "search-corridor-alt122-frontier" or "search-corridor-alt123-frontier" or "search-corridor-alt124-frontier" or "search-corridor-alt125-frontier" or "search-corridor-alt126-frontier" or "search-corridor-alt127-frontier" or "search-corridor-alt128-frontier" or "search-corridor-alt129-frontier" or "search-corridor-alt130-frontier" or "search-corridor-alt131-frontier" or "search-corridor-alt132-frontier" or "search-corridor-alt133-frontier" or "search-corridor-alt134-frontier" or "search-corridor-alt135-frontier" or "search-corridor-alt136-frontier" or "search-corridor-alt137-frontier" or "search-corridor-alt138-frontier" or "search-corridor-alt139-frontier" or "search-corridor-alt140-frontier" or "search-corridor-alt141-frontier" or "search-corridor-alt142-frontier" or "search-corridor-alt143-frontier" or "search-corridor-alt144-frontier" or "search-corridor-alt145-frontier" or "search-corridor-alt146-frontier" or "search-corridor-alt147-frontier" or "search-corridor-alt148-frontier" or "search-corridor-alt149-frontier" or "search-corridor-alt150-frontier" or "search-corridor-alt151-frontier" or "search-corridor-alt152-frontier" or "search-corridor-alt153-frontier" or "search-corridor-alt154-frontier" or "search-corridor-alt155-frontier" or "search-corridor-alt156-frontier" or "search-corridor-alt157-frontier" or "search-corridor-alt158-frontier" or "search-corridor-alt159-frontier" or "search-corridor-alt160-frontier" or "search-corridor-alt161-frontier" or "search-corridor-alt162-frontier" or "search-corridor-alt163-frontier" or "search-corridor-alt164-frontier" or "search-corridor-alt165-frontier" or "search-corridor-alt166-frontier" or "search-corridor-alt167-frontier" or "search-corridor-alt168-frontier" or "search-corridor-alt169-frontier" or "search-corridor-alt170-frontier" or "search-corridor-alt171-frontier" or "search-corridor-alt172-frontier" or "search-corridor-alt173-frontier" or "search-corridor-alt174-frontier" or "search-corridor-alt175-frontier" or "search-corridor-alt176-frontier" or "search-corridor-alt177-frontier" or "search-corridor-alt178-frontier" or "search-corridor-alt179-frontier" or "search-corridor-alt180-frontier" or "search-corridor-alt181-frontier" or "search-corridor-alt182-frontier" or "search-corridor-alt183-frontier" or "search-corridor-alt184-frontier" or "search-corridor-alt185-frontier" or "search-corridor-alt186-frontier" or "search-corridor-alt187-frontier" or "search-corridor-alt188-frontier" or "search-corridor-alt189-frontier" or "search-corridor-alt190-frontier" or "search-corridor-alt191-frontier" or "search-corridor-alt192-frontier" or "search-corridor-alt193-frontier" or "search-corridor-alt194-frontier" or "search-corridor-alt195-frontier" or "search-corridor-alt196-frontier" or "search-corridor-alt197-frontier" or "search-corridor-alt198-frontier" or "search-corridor-alt199-frontier" or "search-corridor-alt200-frontier" or "search-corridor-alt201-frontier" or "search-corridor-alt202-frontier" or "search-corridor-alt203-frontier" or "search-corridor-alt204-frontier" or "search-corridor-alt205-frontier" or "search-corridor-alt206-frontier" or "search-corridor-alt207-frontier" or "search-corridor-alt208-frontier" or "search-corridor-alt209-frontier" or "search-corridor-alt210-frontier" or "search-corridor-alt211-frontier" or "search-corridor-alt212-frontier" or "search-corridor-alt213-frontier" or "search-corridor-alt240-frontier" or "search-corridor-alt239-frontier" or "search-corridor-alt238-frontier" or "search-corridor-alt237-frontier" or "search-corridor-alt236-frontier" or "search-corridor-alt235-frontier" or "search-corridor-alt234-frontier" or "search-corridor-alt233-frontier" or "search-corridor-alt232-frontier" or "search-corridor-alt231-frontier" or "search-corridor-alt230-frontier" or "search-corridor-alt229-frontier" or "search-corridor-alt228-frontier" or "search-corridor-alt227-frontier" or "search-corridor-alt226-frontier" or "search-corridor-alt225-frontier" or "search-corridor-alt224-frontier" or "search-corridor-alt223-frontier" or "search-corridor-alt222-frontier" or "search-corridor-alt221-frontier" or "search-corridor-alt220-frontier" or "search-corridor-alt219-frontier" or "search-corridor-alt218-frontier" or "search-corridor-alt217-frontier" or "search-corridor-alt216-frontier" or "search-corridor-alt215-frontier" or "search-corridor-alt214-frontier" or "search-corridor-alt197-frontier" or "search-corridor-alt196-frontier"
                ? trace.GetProperty("minimumStackPointer").GetInt32()
                : 0xae8c;
            if (usesNativeStackScratch && (minimumStackPointer is < 0x7000 or > 0xafff))
                throw new InvalidDataException($"C2 independent level-five {ordinal} has an invalid native stack boundary.");
            byte[] actualGameplay = usesNativeStackScratch
                ? actualData.AsSpan(0, 0x6000).ToArray().Concat(actualData.AsSpan(0x7000, minimumStackPointer - 0x7000).ToArray())
                    .Concat(actualData.AsSpan(0xb000, 0x2000).ToArray()).ToArray()
                : actualData.AsSpan(0, 0x6000).ToArray().Concat(actualData.AsSpan(0x7000, 0x6000).ToArray()).ToArray();
            byte[] nativeData = Convert.FromHexString(trace.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> expectedRecords = ReadAllocations(trace.GetProperty("allocations"));
            HashSet<ushort> stackScratchRecords = expectedRecords.Where(pair =>
            {
                int pointer = ItemStore.Word(nativeData, pair.Key);
                return usesNativeStackScratch && pointer < 0xb000 && pointer + pair.Value.Length > minimumStackPointer;
            }).Select(pair => pair.Key).ToHashSet();
            bool sameRecordHandles = expectedRecords.Keys.ToHashSet().SetEquals(session.World.Player.Items.Keys);
            bool recordsMatch = sameRecordHandles && expectedRecords.Where(pair => !stackScratchRecords.Contains(pair.Key)).All(pair =>
                session.World.Player.Items.TryGetValue(pair.Key, out byte[]? actual) && actual.AsSpan().SequenceEqual(pair.Value));
            KeyValuePair<ushort, byte[]> differingRecord = expectedRecords.FirstOrDefault(pair =>
                !stackScratchRecords.Contains(pair.Key) &&
                (!session.World.Player.Items.TryGetValue(pair.Key, out byte[]? actual) || !actual.AsSpan().SequenceEqual(pair.Value)));
            string recordDifference = differingRecord.Value is null ? "none" : $"{differingRecord.Key:x4}:{Convert.ToHexString(differingRecord.Value)}!{(session.World.Player.Items.TryGetValue(differingRecord.Key, out byte[]? actual) ? Convert.ToHexString(actual) : "missing")}";
            bool moved = nativeData[0x4e23] != sourceData[0x4e23] || nativeData[0x4e22] != sourceData[0x4e22];
            string nativeMessage = string.Join("\n", trace.GetProperty("statusCalls").EnumerateArray()
                .Select(call => call[1].GetString()));
            string actualGameplayHash = Convert.ToHexStringLower(SHA256.HashData(actualGameplay));
            string expectedGameplayHash = trace.GetProperty("gameplayDataSha256").GetString()!;
            if (result.Moved != moved || actualGameplayHash != expectedGameplayHash ||
                !recordsMatch || (result.Message ?? "") != nativeMessage ||
                session.GeneratedFloorNextHandle != trace.GetProperty("nextHandle").GetUInt16())
            {
                int difference = Enumerable.Range(0, 0x6000).FirstOrDefault(i => actualData[i] != nativeData[i], -1);
                if (difference < 0) difference = Enumerable.Range(0x7000, minimumStackPointer - 0x7000).FirstOrDefault(i => actualData[i] != nativeData[i], -1);
                if (difference < 0) difference = Enumerable.Range(0xb000, 0x2000).FirstOrDefault(i => actualData[i] != nativeData[i], -1);
                throw new InvalidDataException($"C2 independent level-five seed {ordinal} action{trace.GetProperty("action").GetUInt16()} differs from native: moved={result.Moved}/{moved}, position=({actualData[0x4e23]},{actualData[0x4e22]})/({nativeData[0x4e23]},{nativeData[0x4e22]}), data={actualGameplayHash}/{expectedGameplayHash}, firstDifference={(difference < 0 ? "none" : $"{difference:x4}:{actualData[difference]:x2}!={nativeData[difference]:x2}")}, records={session.World.Player.Items.Count}/{expectedRecords.Count} handles={sameRecordHandles} match={recordsMatch}, stackScratchRecords={string.Join(',', stackScratchRecords.Select(handle => handle.ToString("x4")))}, firstRecordDifference={recordDifference}, message='{result.Message}'/'{nativeMessage}', next={session.GeneratedFloorNextHandle:x4}/{trace.GetProperty("nextHandle").GetUInt16():x4}.");
            }
        }
        Console.WriteLine($"PASS C2 independent level-five seed {ordinal} movement: captured native branches match gameplay data and every logical record; unsupported later-month branches refuse unchanged.");
    }

    static void CompareManticoreAttackVariant(NeImage image, JsonElement source, JsonElement trace,
        (uint Seed, short Resistance, short InputHealth, ushort? Damage, short Health, byte Phase, string? DeathReason, string Message) expected)
    {
        byte[] sourceData = Convert.FromHexString(source.GetProperty("dataSegment").GetString()!);
        BinaryPrimitives.WriteUInt32LittleEndian(sourceData.AsSpan(0x4fca), expected.Seed);
        BinaryPrimitives.WriteInt16LittleEndian(sourceData.AsSpan(0x4a1e + 7 * 2), expected.Resistance);
        BinaryPrimitives.WriteInt16LittleEndian(sourceData.AsSpan(0x4e02), expected.InputHealth);
        Dictionary<ushort, byte[]> sourceRecords = ReadAllocations(source.GetProperty("allocations"));
        var objects = new Dictionary<byte, byte[]>();
        var handles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(sourceData, 0x4a66 + index * 2);
            if (handle == 0) continue;
            objects.Add((byte)index, sourceRecords[handle]);
            handles.Add((byte)index, handle);
        }
        var world = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(sourceData, ItemStore.Word(sourceData, 0x4ef0), sourceRecords),
            (short)ItemStore.Word(sourceData, 0x0388), (short)ItemStore.Word(sourceData, 0x038a),
            new(sourceData[0x4e23], sourceData[0x4e22]), objects, handles);
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        EpisodeTwoMoveResult move = session.Move(trace.GetProperty("action").GetUInt16());
        byte[] nativeData = Convert.FromHexString(trace.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> nativeRecords = ReadAllocations(trace.GetProperty("allocations"));
        string nativeMessage = string.Join("\n", trace.GetProperty("statusCalls").EnumerateArray()
            .Select(call => call[1].GetString()).Where(message => message is not null));
        JsonElement[] calls = trace.GetProperty("attackCalls").EnumerateArray().ToArray();
        string[] expectedCalls = expected.Damage.HasValue
            ? ["descriptor", "hit-test", "damage", "apply-damage"]
            : ["descriptor", "hit-test"];
        ushort[] bounds = trace.GetProperty("randomCalls").EnumerateArray()
            .Select(call => call.GetProperty("bound").GetUInt16()).ToArray();
        ushort[] expectedBounds = expected.Damage.HasValue ? [100, 8] : [100];
        int dataDifference = FirstDifference(session.World.Player.Data, nativeData, 0x8000);
        string nativeDeathReason = Encoding.Latin1.GetString(nativeData.AsSpan(0x4e94, 80)).Split('\0')[0];
        string managedDeathReason = Encoding.Latin1.GetString(session.World.Player.Data.AsSpan(0x4e94, 80)).Split('\0')[0];
        bool recordsMatch = session.World.Player.Items.Count == nativeRecords.Count && nativeRecords.All(pair =>
            session.World.Player.Items.TryGetValue(pair.Key, out byte[]? current) &&
            (current.AsSpan().SequenceEqual(pair.Value) || IsViewBuffer(sourceData, pair.Key)));
        if (trace.GetProperty("inputRandom").GetUInt32() != expected.Seed ||
            trace.GetProperty("inputResistance").GetInt16() != expected.Resistance ||
            trace.GetProperty("inputHealth").GetInt16() != expected.InputHealth ||
            trace.GetProperty("nativeReturn").GetInt32() != 0 || !move.Moved || move.Message != nativeMessage ||
            nativeMessage != expected.Message || BinaryPrimitives.ReadInt16LittleEndian(nativeData.AsSpan(0x4e02)) != expected.Health ||
            BinaryPrimitives.ReadInt16LittleEndian(session.World.Player.Data.AsSpan(0x4e02)) != expected.Health ||
            nativeData[0x4fce] != expected.Phase || session.World.Player.Data[0x4fce] != expected.Phase ||
            nativeDeathReason != (expected.DeathReason ?? "") || managedDeathReason != (expected.DeathReason ?? "") ||
            dataDifference >= 0 ||
            !recordsMatch || !calls.Select(call => call.GetProperty("routine").GetString()).SequenceEqual(expectedCalls) ||
            calls[0].GetProperty("descriptor").GetString() != "022a0081" ||
            !bounds.SequenceEqual(expectedBounds) ||
            expected.Damage is ushort damage && calls[3].GetProperty("applyDamage").GetUInt16() != damage)
            throw new InvalidDataException($"C2 Manticore seeded attack (seed 0x{expected.Seed:X8}, input health {expected.InputHealth}, resistance {expected.Resistance}) differs: move={move.Moved}, return={trace.GetProperty("nativeReturn").GetInt32()}, dataDifference=0x{dataDifference:X4}, health {BinaryPrimitives.ReadInt16LittleEndian(nativeData.AsSpan(0x4e02))}/{BinaryPrimitives.ReadInt16LittleEndian(session.World.Player.Data.AsSpan(0x4e02))} expected {expected.Health}, phase {nativeData[0x4fce]}/{session.World.Player.Data[0x4fce]} expected {expected.Phase}, death '{nativeDeathReason}'/'{managedDeathReason}' expected '{expected.DeathReason}', message '{nativeMessage}'/'{move.Message}' expected '{expected.Message}', calls [{string.Join(',', calls.Select(call => call.GetProperty("routine").GetString()))}], random [{string.Join(',', bounds)}], recordsMatch={recordsMatch}.");
    }

    static int FirstDifference(ReadOnlySpan<byte> left, ReadOnlySpan<byte> right, int length)
    {
        for (int index = 0; index < length; index++)
            if (left[index] != right[index]) return index;
        return -1;
    }

    static bool LevelFourDataMatches(byte[] managed, byte[] native) =>
        managed.AsSpan(0, NativeLevelFourStackStart).SequenceEqual(native.AsSpan(0, NativeLevelFourStackStart)) &&
        managed.AsSpan(NativeLevelFourStackEnd, 0xD000 - NativeLevelFourStackEnd)
            .SequenceEqual(native.AsSpan(NativeLevelFourStackEnd, 0xD000 - NativeLevelFourStackEnd));

    static int FirstDifferenceExceptLevelFourStack(byte[] managed, byte[] native)
    {
        int difference = FirstDifference(managed, native, NativeLevelFourStackStart);
        if (difference >= 0) return difference;
        for (int index = NativeLevelFourStackEnd; index < 0xD000; index++)
            if (managed[index] != native[index]) return index;
        return -1;
    }

    static string GlobalAllocationHash(JsonElement allocations)
    {
        using var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> header = stackalloc byte[8];
        foreach (JsonElement allocation in allocations.EnumerateArray())
        {
            BinaryPrimitives.WriteUInt16LittleEndian(header, allocation.GetProperty("handle").GetUInt16());
            BinaryPrimitives.WriteUInt16LittleEndian(header[2..], allocation.GetProperty("offset").GetUInt16());
            BinaryPrimitives.WriteUInt16LittleEndian(header[4..], allocation.GetProperty("length").GetUInt16());
            BinaryPrimitives.WriteUInt16LittleEndian(header[6..], allocation.GetProperty("segment").GetUInt16());
            digest.AppendData(header);
            digest.AppendData(Convert.FromHexString(allocation.GetProperty("hex").GetString()!));
        }
        return Convert.ToHexStringLower(digest.GetHashAndReset());
    }

    static void CheckStoryPageTwelve(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-story-page12-event-oracle.json.gz"));
        byte[] bytes = File.ReadAllBytes(path);
        if (image.Sha256 != SourceHash || Convert.ToHexStringLower(SHA256.HashData(bytes)) !=
            "68075b911e238d92393e6624063a4ffa42398d89903243c6ed1a1006a4aae5dc")
            throw new InvalidDataException("C2 page-twelve native fixture bytes changed.");
        using var file = new MemoryStream(bytes); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        if (root.GetProperty("resultSha256").GetString() != "d9d7fe899899992dfb954bf450ccba66701602aa99229be09134d152ac280584" ||
            root.GetProperty("resource").GetProperty("sha256").GetString() != "c01b63a789bd1f57ffb3ab7b8705163c98b8f0839115c5860e155f10f61d0481" ||
            root.GetProperty("traces").GetArrayLength() != 2)
            throw new InvalidDataException("C2 page-twelve native fixture lineage changed.");
        byte[] page = image.Data(image.Resources.Single(resource => resource.Type == "custom-260" && resource.Name == "12"));
        int pageEnd = Array.IndexOf(page, (byte)'#', 1);
        var pageText = new StringBuilder(pageEnd - 1);
        for (int offset = 1; offset < pageEnd;)
        {
            if (page[offset] == '\r' && offset + 2 < pageEnd && page[offset + 2] == '\r')
            { pageText.Append("\r\n"); offset += 4; }
            else if (page[offset] == '\r') { pageText.Append(' '); offset += 2; }
            else pageText.Append((char)page[offset++]);
        }
        string expectedText = pageText.ToString();
        foreach (JsonElement trace in root.GetProperty("traces").EnumerateArray())
        {
            byte[] data = Convert.FromHexString(trace.GetProperty("inputDataSegment").GetString()!);
            Dictionary<ushort, byte[]> records = ReadAllocations(trace.GetProperty("inputAllocations"));
            var mapObjects = new Dictionary<byte, byte[]>(); var objectHandles = new Dictionary<byte, ushort>();
            for (int index = 1; index <= byte.MaxValue; index++)
            {
                ushort handle = ItemStore.Word(data, 0x4a66 + index * 2);
                if (handle != 0 && records.TryGetValue(handle, out byte[]? record))
                { mapObjects.Add((byte)index, record); objectHandles.Add((byte)index, handle); }
            }
            var world = new RecoveredEpisodeTwoStartWorld(
                new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4ef0), records),
                (short)ItemStore.Word(data, 0x0388), (short)ItemStore.Word(data, 0x038a),
                new(data[0x4e23], data[0x4e22]), mapObjects, objectHandles);
            var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false,
                movementAllowed: true, generatedFloorNextHandle: trace.GetProperty("nextHandle").GetUInt16());
            EpisodeTwoMoveResult move = session.Move(trace.GetProperty("action").GetUInt16());
            byte[] expectedData = Convert.FromHexString(trace.GetProperty("outputDataSegment").GetString()!);
            bool shouldOpen = !trace.GetProperty("alreadySeen").GetBoolean();
            JsonElement[] presentationCalls = trace.GetProperty("storyPageCalls").EnumerateArray().ToArray();
            bool pageWindowCreated = presentationCalls.Any(call => call.GetProperty("name").GetString() == "CREATEWINDOW");
            EpisodeTwoStoryView? story = session.Snapshot().Story;
            int difference = FirstDifference(session.World.Player.Data, expectedData, 0x6000);
            if (!move.Moved || move.Message is not null || difference >= 0 ||
                pageWindowCreated != shouldOpen ||
                (shouldOpen ? story is null || story.Page != 12 || story.HasNext || story.Text != expectedText : story is not null) ||
                session.World.Player.Data[0x4e40] != 1)
                throw new InvalidDataException($"C2 page-twelve {trace.GetProperty("label").GetString()} differs: moved={move.Moved}, message='{move.Message}', data={difference:x4}:{(difference < 0 ? (byte)0 : session.World.Player.Data[difference]):x2}/{(difference < 0 ? (byte)0 : expectedData[difference]):x2}, pageWindowCreated={pageWindowCreated}, story={story?.Page}/{story?.HasNext}/textMatch={story?.Text == expectedText}, flag={session.World.Player.Data[0x4e40]}/{expectedData[0x4e40]}.");
            if (shouldOpen)
            {
                byte[] before = session.World.Player.Data.ToArray();
                try { session.Move(7); throw new InvalidDataException("C2 page-twelve story allowed movement before dismissal."); }
                catch (NotSupportedException exception) when (exception.Message == "Continue the story before moving.") { }
                if (!session.World.Player.Data.AsSpan().SequenceEqual(before) || session.AdvanceStory().Story is not null)
                    throw new InvalidDataException("C2 page-twelve dismissal did not close without changing movement state.");
            }
        }
        Console.WriteLine("PASS C2 level-five page-twelve event: native first-entry/repeat movement, event flag, story text and dismissal match; allocator snapshots are not compared across the native UI boundary.");
    }

    static void CheckGeneratedSceneInputs(NeImage image)
    {
        using Stream inputResource = typeof(EpisodeTwoGeneratedLevelMovementSelfTest).Assembly
            .GetManifestResourceStream("CastleOfTheWinds.EpisodeTwoGeneratedSceneInputsOracle.gz")
            ?? throw new InvalidDataException("C2 generated-scene source inputs are missing.");
        using MemoryStream inputBytes = new(); inputResource.CopyTo(inputBytes);
        byte[] compressedInputs = inputBytes.ToArray();
        if (image.Sha256 != SourceHash || Convert.ToHexStringLower(SHA256.HashData(compressedInputs)) !=
            "b702779163f485a19ff0cc3616d4040aa9799de5c6f07aeaf4a7fe4bf37a4b52")
            throw new InvalidDataException("C2 generated-scene source input fixture changed.");
        using var inputFile = new MemoryStream(compressedInputs); using var inputGzip = new GZipStream(inputFile, CompressionMode.Decompress);
        using JsonDocument inputFixture = JsonDocument.Parse(inputGzip); JsonElement root = inputFixture.RootElement;
        if (root.GetProperty("sceneFixtureSha256").GetString() != GeneratedSceneFixtureHash ||
            root.GetProperty("frames").GetArrayLength() != 486)
            throw new InvalidDataException("C2 generated-scene source inputs no longer match the native painter fixture.");

        using Stream sceneResource = typeof(EpisodeTwoGeneratedLevelMovementSelfTest).Assembly
            .GetManifestResourceStream("CastleOfTheWinds.EpisodeTwoGeneratedSceneOracle.gz")
            ?? throw new InvalidDataException("C2 generated-scene painter fixture is missing.");
        using GZipStream sceneGzip = new(sceneResource, CompressionMode.Decompress);
        using JsonDocument sceneFixture = JsonDocument.Parse(sceneGzip);
        foreach (JsonElement input in root.GetProperty("frames").EnumerateArray())
        {
            string label = input.GetProperty("label").GetString()!;
            JsonElement expected = sceneFixture.RootElement.GetProperty("frames").EnumerateArray()
                .Single(frame => frame.GetProperty("label").GetString() == label);
            byte[] data = new byte[0x10000];
            Convert.FromHexString(input.GetProperty("sourceDataSegment").GetString()!).CopyTo(data, 0);
            Dictionary<ushort, byte[]> records = ReadAllocations(input.GetProperty("sourceAllocations"));
            var player = new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4ef0), records);
            var mapObjects = new Dictionary<byte, byte[]>(); var objectHandles = new Dictionary<byte, ushort>();
            foreach (JsonElement item in input.GetProperty("sourceObjects").EnumerateArray())
            {
                byte index = item.GetProperty("index").GetByte();
                mapObjects.Add(index, Convert.FromHexString(item.GetProperty("recordHex").GetString()!));
                objectHandles.Add(index, item.GetProperty("handle").GetUInt16());
            }
            var world = new RecoveredEpisodeTwoStartWorld(player, (short)ItemStore.Word(data, 0x0388),
                (short)ItemStore.Word(data, 0x038a), new(data[0x4e23], data[0x4e22]), mapObjects, objectHandles);
            ushort level = ItemStore.Word(data, 0x0096);
            var copy = world with { Player = player with { Items = ReadAllocations(input.GetProperty("sourceAllocations")) } };
            var published = EpisodeTwoSceneGraphicsRecovery.ReadExecutableScene(image, copy, level);
            if (published == null) throw new InvalidDataException($"Published scene unavailable for {label}.");
            CompareGeneratedScene(published, expected, world);
            if (label is not ("level3-additional-source" or "level3-shade-story-arrival" or "level4-additional-source" or
                "level4-spider-arrival-1" or "levelFourStairRoute-4" or "level5-independent-1")) continue;
            string mapHash = Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0x0cf2, 0x3000)));
            string actorHash = EpisodeTwoSceneGraphicsRecovery.GeneratedCreatureRecordsHash(world);
            string objectHash = EpisodeTwoSceneGraphicsRecovery.GeneratedMapObjectsHash(world);
            string floorContentsHash = EpisodeTwoSceneGraphicsRecovery.GeneratedFloorContentsHash(world);
            string inputHash = EpisodeTwoSceneGraphicsRecovery.GeneratedSceneInputHash(data);
            if (mapHash != input.GetProperty("mapSha256").GetString() ||
                actorHash != input.GetProperty("creatureRecordsSha256").GetString() ||
                objectHash != input.GetProperty("sourceObjectsSha256").GetString() ||
                floorContentsHash != input.GetProperty("floorContentsSha256").GetString() ||
                inputHash != input.GetProperty("sceneInputSha256").GetString())
                throw new InvalidDataException($"C2 generated-scene source reconstruction {label} differs: map={mapHash}, actors={actorHash}, objects={objectHash}, floor={floorContentsHash}, scene={inputHash}.");
            bool frameExists = sceneFixture.RootElement.GetProperty("frames").EnumerateArray().Any(frame =>
                frame.GetProperty("level").GetInt32() == ItemStore.Word(data, 0x0096) &&
                frame.GetProperty("mapSha256").GetString() == mapHash &&
                frame.GetProperty("creatureRecordsSha256").GetString() == actorHash &&
                frame.GetProperty("sourceObjectsSha256").GetString() == objectHash &&
                frame.GetProperty("floorContentsSha256").GetString() == floorContentsHash &&
                frame.GetProperty("sceneInputSha256").GetString() == inputHash &&
                frame.GetProperty("playerPosition")[0].GetByte() == data[0x4E23] &&
                frame.GetProperty("playerPosition")[1].GetByte() == data[0x4E22]);
            if (!frameExists) throw new InvalidDataException($"C2 generated-scene source reconstruction {label} has no painter frame: level={ItemStore.Word(data, 0x0096)}, position=({data[0x4E23]},{data[0x4E22]}), map={mapHash}, actors={actorHash}, objects={objectHash}, scene={inputHash}.");
            RecoveredSceneGraphics actual = EpisodeTwoSceneGraphicsRecovery.Read(image, world);
            CompareGeneratedScene(actual, expected, world);
            if (label is "level3-additional-source" or "level4-additional-source" or "level4-spider-arrival-1")
            {
                data[0x5FFF] ^= 1;
                RecoveredSceneGraphics composed = EpisodeTwoSceneGraphicsRecovery.Read(image, world);
                CompareGeneratedScene(composed, expected, world);
            }
        }
        Console.WriteLine("PASS C2 generated-scene native inputs: all 486 Level 3–5 frames match the published renderer; the native level3/4 movement sources match generated composition, and the level-four stair-route compatible-bitmap frame replays.");
    }

    static void CheckGeneratedTerrainMosaics(NeImage image)
    {
        using Stream resource = typeof(EpisodeTwoGeneratedLevelMovementSelfTest).Assembly
            .GetManifestResourceStream("CastleOfTheWinds.EpisodeTwoGeneratedTerrainTilesOracle.gz")
            ?? throw new InvalidDataException("C2 generated-terrain fixture is missing.");
        using GZipStream gzip = new(resource, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip);
        foreach (JsonElement native in fixture.RootElement.GetProperty("visibleTerrainMosaicScenes").EnumerateArray())
        {
            byte[] data = new byte[0x10000];
            Convert.FromHexString(native.GetProperty("dataSegment").GetString()!).CopyTo(data, 0);
            byte objectIndex = native.GetProperty("mapObjectIndex").GetByte();
            byte[] mapObject = Convert.FromHexString(native.GetProperty("mapObjectRecordHex").GetString()!);
            ushort mapObjectHandle = native.GetProperty("mapObjectHandle").GetUInt16();
            var player = new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4ef0),
                new Dictionary<ushort, byte[]> { [mapObjectHandle] = mapObject.ToArray() });
            var world = new RecoveredEpisodeTwoStartWorld(player, (short)native.GetProperty("dimensions")[0].GetInt32(),
                (short)native.GetProperty("dimensions")[1].GetInt32(), new(data[0x4e23], data[0x4e22]),
                new Dictionary<byte, byte[]> { [objectIndex] = mapObject }, new Dictionary<byte, ushort> { [objectIndex] = mapObjectHandle });
            RecoveredSceneGraphics actual = EpisodeTwoSceneGraphicsRecovery.Read(image, world);
            CompareGeneratedScene(actual, native, world);
        }
        JsonElement levelFour = fixture.RootElement.GetProperty("visibleTerrainMosaicScenes").EnumerateArray()
            .Single(scene => scene.GetProperty("level").GetInt32() == 4);
        JsonElement[] visiblePairs = levelFour.GetProperty("visiblePairs").EnumerateArray().ToArray();
        int targetIndex = Array.FindIndex(visiblePairs, pair => pair.GetProperty("terrain").GetByte() == 34 &&
            pair.GetProperty("flags").GetByte() == 3);
        int size = levelFour.GetProperty("dimensions")[0].GetInt32();
        int targetY = targetIndex / size, targetX = targetIndex % size;
        byte selectorObjectIndex = levelFour.GetProperty("mapObjectIndex").GetByte();
        ushort objectHandle = levelFour.GetProperty("mapObjectHandle").GetUInt16();
        foreach (JsonElement probe in fixture.RootElement.GetProperty("mapObjectSelectorProbes").EnumerateArray())
        {
            byte[] data = new byte[0x10000];
            Convert.FromHexString(levelFour.GetProperty("dataSegment").GetString()!).CopyTo(data, 0);
            byte[] mapObject = Convert.FromHexString(levelFour.GetProperty("mapObjectRecordHex").GetString()!);
            mapObject[4] = probe.GetProperty("selector").GetByte();
            var player = new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4ef0),
                new Dictionary<ushort, byte[]> { [objectHandle] = mapObject.ToArray() });
            var world = new RecoveredEpisodeTwoStartWorld(player, (short)size, (short)size,
                new(data[0x4e23], data[0x4e22]), new Dictionary<byte, byte[]> { [selectorObjectIndex] = mapObject },
                new Dictionary<byte, ushort> { [selectorObjectIndex] = objectHandle });
            RecoveredSceneGraphics actual = EpisodeTwoSceneGraphicsRecovery.Read(image, world);
            ushort expectedIcon = probe.GetProperty("expectedIcon").GetUInt16();
            ushort[] icons = actual.Operations.Where(draw => draw.Kind == 2 && draw.X == targetX * 32 &&
                draw.Y == targetY * 32 && draw.ResourceId != 0x143 && draw.ResourceId != 0x144)
                .Select(draw => draw.ResourceId).ToArray();
            if (expectedIcon == 0 ? icons.Length != 0 : !icons.AsSpan().SequenceEqual([expectedIcon]))
                throw new InvalidDataException($"C2 class-11 selector {probe.GetProperty("selector").GetByte()} does not use native icon {expectedIcon}.");
        }
        Console.WriteLine("PASS C2 generated terrain painter: zero-scroll levels3–5 with indexed empty overlay records match three original mixed-map 1088:03e0 streams.");
    }

    static void CheckGeneratedActorOverlay(NeImage image)
    {
        using Stream resource = typeof(EpisodeTwoGeneratedLevelMovementSelfTest).Assembly
            .GetManifestResourceStream("CastleOfTheWinds.EpisodeTwoGeneratedTerrainTilesOracle.gz")
            ?? throw new InvalidDataException("C2 generated-terrain fixture is missing.");
        using GZipStream gzip = new(resource, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip);
        byte[] creatureDefinitions = image.Data(image.Segments[15]);
        foreach (string name in new[] { "actorOverlayScene", "mirroredActorOverlayScene" })
        {
            JsonElement frame = fixture.RootElement.GetProperty(name);
            byte[] data = new byte[65536];
            Convert.FromHexString(frame.GetProperty("dataSegment").GetString()!).CopyTo(data, 0);
            Dictionary<ushort, byte[]> items = ReadAllocations(frame.GetProperty("allocations"));
            Dictionary<byte, byte[]> mapObjects = frame.GetProperty("mapObjects").EnumerateArray().ToDictionary(
                item => item.GetProperty("index").GetByte(), item => Convert.FromHexString(item.GetProperty("recordHex").GetString()!));
            Dictionary<byte, ushort> objectHandles = frame.GetProperty("mapObjects").EnumerateArray().ToDictionary(
                item => item.GetProperty("index").GetByte(), item => item.GetProperty("handle").GetUInt16());
            var player = new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4EF0), items);
            var world = new RecoveredEpisodeTwoStartWorld(player,
                (short)frame.GetProperty("dimensions")[0].GetInt32(), (short)frame.GetProperty("dimensions")[1].GetInt32(),
                new(data[0x4E23], data[0x4E22]), mapObjects, objectHandles);
            JsonElement actorMove = frame.GetProperty("syntheticActorMove");
            ushort actorHandle = actorMove.GetProperty("handle").GetUInt16();
            byte[] expectedBefore = Convert.FromHexString(actorMove.GetProperty("inputRecordHex").GetString()!);
            byte[] expectedAfter = Convert.FromHexString(actorMove.GetProperty("recordAfterHex").GetString()!);
            byte[] actor = items[actorHandle];
            bool nativeGate = frame.GetProperty("actorDrawGate").GetBoolean();
            if (!actor.AsSpan().SequenceEqual(expectedBefore) ||
                EpisodeTwoEntityGraphicsRules.ShouldDraw(data, actor, creatureDefinitions) != nativeGate)
                throw new InvalidDataException($"C2 {name} actor fixture input or facing gate differs from native.");
            RecoveredSceneGraphics actual = EpisodeTwoSceneGraphicsRecovery.Read(image, world);
            CompareGeneratedScene(actual, frame, world);
            if (!actor.AsSpan().SequenceEqual(expectedAfter))
                throw new InvalidDataException($"C2 {name} actor draw did not set the native seen bit in record byte 0x0b.");
            if (name == "actorOverlayScene")
            {
                // Native 1088:03e0 paints left to right, then repeats both tiles in roster order.
                expectedBefore.CopyTo(actor, 0);
                byte[] roster = items[ItemStore.Word(data, 0x4FD2)];
                byte[] second = items[ItemStore.Word(roster, 6)];
                int source = 0x0CF2 + (second[22] * 64 + second[23]) * 3;
                int target = 0x0CF2 + (22 * 64 + 14) * 3;
                data[target] = 16;
                data[target + 1] = 2;
                data[target + 2] = data[source + 2];
                data[source + 2] = 0;
                second[22] = 22;
                second[23] = 14;
                var published = EpisodeTwoSceneGraphicsRecovery.ReadExecutableScene(image, world, 3);
                if (published == null || (actor[11] & second[11] & 1) == 0 ||
                    !published.Operations.Where(d => d.Kind == 2).Select(d => d.ResourceId)
                    .SequenceEqual(new ushort[] { 2, 378, 2, 368, 2, 368, 2, 378, 323 }) ||
                    !published.Operations.SequenceEqual(EpisodeTwoSceneGraphicsRecovery.Read(image, world).Operations))
                    throw new InvalidDataException("Published Level 3 actor redraw order differs from native.");
            }
        }
        JsonElement overlap = fixture.RootElement.GetProperty("mirroredActorFloorItemScene");
        byte[] overlapData = new byte[65536];
        Convert.FromHexString(overlap.GetProperty("dataSegment").GetString()!).CopyTo(overlapData, 0);
        overlapData[0x5FFF] ^= 1;
        Dictionary<ushort, byte[]> overlapItems = ReadAllocations(overlap.GetProperty("allocations"));
        Dictionary<byte, byte[]> overlapObjects = overlap.GetProperty("mapObjects").EnumerateArray()
            .ToDictionary(item => item.GetProperty("index").GetByte(),
                item => Convert.FromHexString(item.GetProperty("recordHex").GetString()!));
        Dictionary<byte, ushort> overlapHandles = overlap.GetProperty("mapObjects").EnumerateArray()
            .ToDictionary(item => item.GetProperty("index").GetByte(), item => item.GetProperty("handle").GetUInt16());
        byte overlapIndex = overlapData[0x0CF2 + (22 * 64 + 16) * 3 + 2];
        byte[] overlapObject = overlapObjects[overlapIndex];
        byte[] overlapContainer = overlapItems[ItemStore.Word(overlapObject, 2)];
        byte[] overlapItem = overlapItems[ItemStore.Word(overlapContainer, 43)];
        ushort overlapIcon = EpisodeTwoItemGraphicsRules.ReadIcon(image, overlapItem, overlapData);
        var overlapPlayer = new RecoveredEpisodeTwoNewPlayer(overlapData, ItemStore.Word(overlapData, 0x4EF0), overlapItems);
        var overlapWorld = new RecoveredEpisodeTwoStartWorld(overlapPlayer, 48, 48,
            new(overlapData[0x4E23], overlapData[0x4E22]), overlapObjects, overlapHandles);
        RecoveredSceneGraphics overlapScene = EpisodeTwoSceneGraphicsRecovery.Read(image, overlapWorld);
        var publishedOverlap = EpisodeTwoSceneGraphicsRecovery.ReadExecutableScene(image, overlapWorld, 3);
        if (publishedOverlap == null || !publishedOverlap.Operations.SequenceEqual(overlapScene.Operations) ||
            overlapScene.Operations.Any(draw => draw.Kind == 2 && draw.ResourceId == overlapIcon &&
                draw.X == 16 * 32 && draw.Y == 22 * 32) ||
            overlap.GetProperty("operations").EnumerateArray().Any(operation => operation[0].GetInt32() == 2 &&
                operation[1].GetInt32() == overlapIcon && operation[2].GetInt32() == 16 * 32 &&
                operation[3].GetInt32() == 22 * 32))
            throw new InvalidDataException("C2 mirrored actor floor-item composition differs from native 1088:08fa, which returns before drawing its linked floor contents.");
        Console.WriteLine("PASS C2 generated actor overlays: native standard and mirrored icons appear in initial and actor-list passes; facing gates and seen-bit changes match 1088:08fa.");
    }

    static void CheckGeneratedFloorContents(NeImage image)
    {
        using Stream inputsResource = typeof(EpisodeTwoGeneratedLevelMovementSelfTest).Assembly
            .GetManifestResourceStream("CastleOfTheWinds.EpisodeTwoGeneratedSceneInputsOracle.gz")
            ?? throw new InvalidDataException("C2 generated-scene inputs are missing.");
        using GZipStream inputsGzip = new(inputsResource, CompressionMode.Decompress);
        using JsonDocument inputs = JsonDocument.Parse(inputsGzip);
        JsonElement frame = inputs.RootElement.GetProperty("frames").EnumerateArray()
            .Single(item => item.GetProperty("label").GetString() == "level3-spider-route-20");
        using Stream scenesResource = typeof(EpisodeTwoGeneratedLevelMovementSelfTest).Assembly
            .GetManifestResourceStream("CastleOfTheWinds.EpisodeTwoGeneratedSceneOracle.gz")
            ?? throw new InvalidDataException("C2 generated-scene painter fixture is missing.");
        using GZipStream scenesGzip = new(scenesResource, CompressionMode.Decompress);
        using JsonDocument scenes = JsonDocument.Parse(scenesGzip);
        JsonElement expected = scenes.RootElement.GetProperty("frames").EnumerateArray()
            .Single(item => item.GetProperty("label").GetString() == "level3-spider-route-20");
        byte[] data = new byte[0x10000];
        Convert.FromHexString(frame.GetProperty("sourceDataSegment").GetString()!).CopyTo(data, 0);
        Dictionary<ushort, byte[]> records = ReadAllocations(frame.GetProperty("sourceAllocations"));
        var mapObjects = new Dictionary<byte, byte[]>(); var objectHandles = new Dictionary<byte, ushort>();
        foreach (JsonElement item in frame.GetProperty("sourceObjects").EnumerateArray())
        {
            byte index = item.GetProperty("index").GetByte();
            mapObjects.Add(index, Convert.FromHexString(item.GetProperty("recordHex").GetString()!));
            objectHandles.Add(index, item.GetProperty("handle").GetUInt16());
        }
        int cellOffset = 0x0CF2 + (19 * 64 + 15) * 3;
        byte mapIndex = data[cellOffset + 2];
        byte[] mapObject = mapObjects[mapIndex];
        ushort containerHandle = ItemStore.Word(mapObject, 2);
        byte[] container = records[containerHandle];
        ushort itemHandle = ItemStore.Word(container, 43);
        byte[] floorItem = records[itemHandle];
        if (mapIndex != 17 || data[cellOffset + 1] != 2 || ItemStore.Word(container, 36) != 1 ||
            floorItem[0] != 1 || floorItem[1] != 27 || (floorItem[9] & 1) != 0)
            throw new InvalidDataException("C2 native floor-item source no longer contains its recorded visible unidentified item.");
        List<SceneDraw> native = EpisodeTwoSceneGraphicsRecovery.ReadOperations(expected.GetProperty("operations"));
        if (!native.Contains(new(2, 70, 480, 608, 32, 32)))
            throw new InvalidDataException("C2 native scene no longer draws floor-item icon70 at the recorded cell.");
        var player = new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4EF0), records);
        var world = new RecoveredEpisodeTwoStartWorld(player, 48, 48, new(data[0x4E23], data[0x4E22]), mapObjects, objectHandles);
        data[0x5FFF] ^= 1;
        RecoveredSceneGraphics actual = EpisodeTwoSceneGraphicsRecovery.Read(image, world);
        CompareGeneratedScene(actual, expected, world);
        JsonElement pileInput = inputs.RootElement.GetProperty("frames").EnumerateArray()
            .Single(item => item.GetProperty("label").GetString() == "level3-native-generic-pile-overlay");
        JsonElement pileExpected = scenes.RootElement.GetProperty("frames").EnumerateArray()
            .Single(item => item.GetProperty("label").GetString() == "level3-native-generic-pile-overlay");
        byte[] pileData = new byte[0x10000];
        Convert.FromHexString(pileInput.GetProperty("sourceDataSegment").GetString()!).CopyTo(pileData, 0);
        Dictionary<ushort, byte[]> pileRecords = ReadAllocations(pileInput.GetProperty("sourceAllocations"));
        Dictionary<byte, byte[]> pileObjects = pileInput.GetProperty("sourceObjects").EnumerateArray()
            .ToDictionary(item => item.GetProperty("index").GetByte(),
                item => Convert.FromHexString(item.GetProperty("recordHex").GetString()!));
        Dictionary<byte, ushort> pileObjectHandles = pileInput.GetProperty("sourceObjects").EnumerateArray()
            .ToDictionary(item => item.GetProperty("index").GetByte(), item => item.GetProperty("handle").GetUInt16());
        int pileCellOffset = 0x0CF2 + (19 * 64 + 15) * 3;
        byte pileObjectIndex = pileData[pileCellOffset + 2];
        byte[] pileContainer = pileRecords[ItemStore.Word(pileObjects[pileObjectIndex], 2)];
        if (pileObjectIndex != 17 || ItemStore.Word(pileContainer, 36) != 2 || ItemStore.Word(pileContainer, 38) != 2 ||
            !EpisodeTwoSceneGraphicsRecovery.ReadOperations(pileExpected.GetProperty("operations"))
                .Contains(new(2, 0x5F, 480, 608, 32, 32)))
            throw new InvalidDataException("C2 native multi-item floor scene no longer selects pile icon0x5f at the recorded cell.");
        var pilePlayer = new RecoveredEpisodeTwoNewPlayer(pileData, ItemStore.Word(pileData, 0x4EF0), pileRecords);
        var pileWorld = new RecoveredEpisodeTwoStartWorld(pilePlayer, 48, 48,
            new(pileData[0x4E23], pileData[0x4E22]), pileObjects, pileObjectHandles);
        Dictionary<ushort, byte[]> compositionRecords = pileRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        Dictionary<byte, byte[]> compositionObjects = pileObjects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        byte[] compositionData = pileData.ToArray();
        RecoveredSceneGraphics exactPileScene = EpisodeTwoSceneGraphicsRecovery.Read(image, pileWorld);
        CompareGeneratedScene(exactPileScene, pileExpected, pileWorld);
        var compositionPlayer = new RecoveredEpisodeTwoNewPlayer(compositionData,
            ItemStore.Word(compositionData, 0x4EF0), compositionRecords);
        var compositionWorld = new RecoveredEpisodeTwoStartWorld(compositionPlayer, 48, 48,
            new(compositionData[0x4E23], compositionData[0x4E22]), compositionObjects, pileObjectHandles);
        compositionData[0x5FFF] ^= 1;
        RecoveredSceneGraphics pileScene = EpisodeTwoSceneGraphicsRecovery.Read(image, compositionWorld);
        CompareGeneratedScene(pileScene, pileExpected, compositionWorld);
        data[0x5FFF] ^= 1;
        ItemStore.Put(container, 43, 0);
        RequireGeneratedSceneRefusal(image, world, "missing floor-item handle");
        Console.WriteLine("PASS C2 generated floor-item overlays: single items draw selected icons, multi-item piles draw native icon0x5f, and missing item handles refuse.");
    }

    static void RequireGeneratedSceneRefusal(NeImage image, RecoveredEpisodeTwoStartWorld world, string caseName)
    {
        try { _ = EpisodeTwoSceneGraphicsRecovery.Read(image, world); }
        catch (NotSupportedException ex) when (ex.Message ==
            "C2 generated-floor scenes require an exact native painter frame or zero-scroll normal-color terrain with supported floor lists and actor links.")
        { return; }
        throw new InvalidDataException($"C2 generated scene accepted unrecovered {caseName} state.");
    }

    static Dictionary<ushort, byte[]> ReadAllocations(JsonElement allocations) => allocations.EnumerateArray()
        .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
            item => Convert.FromHexString(item.GetProperty("hex").GetString()!));

    static JsonElement FindGeneratedSceneFrame(JsonElement fixture, RecoveredEpisodeTwoStartWorld world)
    {
        byte[] data = world.Player.Data;
        string mapHash = Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0x0CF2, 0x3000)));
        JsonElement[] matches = fixture.GetProperty("frames").EnumerateArray().Where(frame =>
            frame.GetProperty("level").GetInt32() == ItemStore.Word(data, 0x0096) &&
            frame.GetProperty("mapSha256").GetString() == mapHash &&
            frame.GetProperty("creatureRecordsSha256").GetString() == EpisodeTwoSceneGraphicsRecovery.GeneratedCreatureRecordsHash(world) &&
            frame.GetProperty("floorContentsSha256").GetString() == EpisodeTwoSceneGraphicsRecovery.GeneratedFloorContentsHash(world) &&
            frame.GetProperty("sceneInputSha256").GetString() == EpisodeTwoSceneGraphicsRecovery.GeneratedSceneInputHash(data) &&
            frame.GetProperty("playerPosition")[0].GetByte() == data[0x4E23] &&
            frame.GetProperty("playerPosition")[1].GetByte() == data[0x4E22]).ToArray();
        if (matches.Length != 1)
            throw new InvalidDataException($"C2 generated-scene frame selection is ambiguous or missing: matches={matches.Length}, level={ItemStore.Word(data, 0x0096)}, map={mapHash}, actors={EpisodeTwoSceneGraphicsRecovery.GeneratedCreatureRecordsHash(world)}, floor={EpisodeTwoSceneGraphicsRecovery.GeneratedFloorContentsHash(world)}, input={EpisodeTwoSceneGraphicsRecovery.GeneratedSceneInputHash(data)}, position=({data[0x4E23]},{data[0x4E22]}).");
        return matches[0];
    }

    static void CompareGeneratedScene(RecoveredSceneGraphics actual, JsonElement frame,
        RecoveredEpisodeTwoStartWorld world)
    {
        byte[] data = world.Player.Data;
        int width = frame.GetProperty("dimensions")[0].GetInt32();
        int height = frame.GetProperty("dimensions")[1].GetInt32();
        if (actual.Scene.Width != width || actual.Scene.Height != height ||
                actual.Scene.Start.X != data[0x4E23] || actual.Scene.Start.Y != data[0x4E22] ||
                actual.Scene.Cells.Count != width * height)
            throw new InvalidDataException("C2 generated-floor scene dimensions or position differ from native.");
        List<SceneDraw> expected = EpisodeTwoSceneGraphicsRecovery.ReadOperations(frame.GetProperty("operations"))
            .Where(draw => draw.Kind != 2 || draw.ResourceId is not (0x143 or 0x144)).ToList();
        if ((data[0x4E20] & 1) == 0)
            expected.Add(new(2, checked((ushort)(0x144 - (data[0x4E28] == 0 ? 1 : 0))),
                checked((short)(data[0x4E23] * 32)), checked((short)(data[0x4E22] * 32)), 32, 32));
        if (!actual.Operations.SequenceEqual(expected))
        {
            int mismatch = Enumerable.Range(0, Math.Min(actual.Operations.Count, expected.Count))
                .FirstOrDefault(index => actual.Operations[index] != expected[index], -1);
            throw new InvalidDataException($"C2 generated-floor native paint operations changed: counts={actual.Operations.Count}/{expected.Count}, firstDifference={mismatch}, actual={(mismatch >= 0 ? actual.Operations[mismatch] : null)}, expected={(mismatch >= 0 ? expected[mismatch] : null)}, actualWindow={string.Join(";", actual.Operations.Skip(Math.Max(0, mismatch - 2)).Take(5))}, expectedWindow={string.Join(";", expected.Skip(Math.Max(0, mismatch - 2)).Take(5))}.");
        }
    }

    static bool IsViewBuffer(byte[] data, ushort handle)
    {
        ushort pointer = ItemStore.Word(data, handle);
        return pointer is >= 0xde30 and < 0xe010;
    }
}

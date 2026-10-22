// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1008:1d4c; signature and types are provisional.
// Calls: [FUN_1060_0000, FUN_1058_1d3a, FUN_1058_1cd2, FUN_1010_00bc, FUN_1010_01e0, KERNEL::WRITEPRIVATEPROFILESTRING, FUN_1010_03fe]
// Callers: [WNDPROC]

void __cdecl16far FUN_1008_1d4c(void)

{
  int iVar1;
  undefined2 uVar2;
  int unaff_BP;
  undefined2 unaff_SS;
  undefined2 uVar3;
  undefined1 auStack_125 [129];
  undefined1 local_a4 [128];
  undefined1 local_24 [32];
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  iVar1 = FUN_1058_1cd2(0x80,auStack_125 + 1);
  auStack_125[iVar1] = 0x5c;
  FUN_1060_0000(auStack_125 + iVar1 + 1,0x2e2);
  uVar2 = FUN_1010_01e0(auStack_125 + iVar1 + 1,0x199);
  FUN_1010_00bc(uVar2);
  FUN_1058_1d3a(0x2174,0x1010,local_a4,unaff_SS);
  WRITEPRIVATEPROFILESTRING
            (0x1058,auStack_125 + 1,unaff_SS,(undefined1 *)&DAT_10f8_40ae,0x10f8,local_a4,unaff_SS,
             0xb8);
  FUN_1058_1d3a(0x2211,0x2cf0,local_a4,unaff_SS);
  uVar3 = 0x10f8;
  WRITEPRIVATEPROFILESTRING
            (0x1058,auStack_125 + 1,unaff_SS,(undefined1 *)&DAT_10f8_418e,0x10f8,local_a4,unaff_SS,
             0xb8);
  FUN_1058_1d3a(0x2208,0x2cf0,local_a4,unaff_SS);
  uVar2 = 0x10f8;
  WRITEPRIVATEPROFILESTRING
            (0x1058,auStack_125 + 1,unaff_SS,(undefined1 *)&DAT_10f8_48c2,0x10f8,local_a4,unaff_SS,
             0xb8);
  FUN_1010_03fe(DAT_10f8_4c6e,local_24,10,uVar2,uVar3);
  FUN_1058_1d3a(0x2163,0x1010,local_a4,unaff_SS);
  uVar2 = 0x10f8;
  WRITEPRIVATEPROFILESTRING
            (0x1058,auStack_125 + 1,unaff_SS,local_24,unaff_SS,local_a4,unaff_SS,0xb8);
  FUN_1010_03fe(DAT_10f8_00b2,local_24,10,uVar2);
  FUN_1058_1d3a(0x21da,0x1010,local_a4,unaff_SS);
  uVar2 = 0x10f8;
  WRITEPRIVATEPROFILESTRING
            (0x1058,auStack_125 + 1,unaff_SS,local_24,unaff_SS,local_a4,unaff_SS,0xb8);
  FUN_1010_03fe(DAT_10f8_00b4,local_24,10,uVar2);
  FUN_1058_1d3a(0x21f4,0x1010,local_a4,unaff_SS);
  uVar2 = 0x10f8;
  WRITEPRIVATEPROFILESTRING
            (0x1058,auStack_125 + 1,unaff_SS,local_24,unaff_SS,local_a4,unaff_SS,0xb8);
  FUN_1010_03fe(DAT_10f8_4c5a,local_24,10,uVar2);
  FUN_1058_1d3a(0x2226,0x1010,local_a4,unaff_SS);
  uVar3 = 0x10f8;
  WRITEPRIVATEPROFILESTRING
            (0x1058,auStack_125 + 1,unaff_SS,local_24,unaff_SS,local_a4,unaff_SS,0xb8);
  FUN_1010_03fe(DAT_10f8_05b2,local_24,10);
  FUN_1058_1d3a(0x2232,0x1010,local_a4,unaff_SS);
  uVar2 = 0x10f8;
  WRITEPRIVATEPROFILESTRING
            (0x1058,auStack_125 + 1,unaff_SS,local_24,unaff_SS,local_a4,unaff_SS,0xb8);
  FUN_1010_03fe(DAT_10f8_4d23,local_24,10,uVar2,uVar3);
  FUN_1058_1d3a(0x21d1,0x1010,local_a4,unaff_SS);
  uVar2 = 0x10f8;
  WRITEPRIVATEPROFILESTRING
            (0x1058,auStack_125 + 1,unaff_SS,local_24,unaff_SS,local_a4,unaff_SS,0xb8);
  FUN_1010_03fe(DAT_10f8_01ca,local_24,10,uVar2);
  FUN_1058_1d3a(0x221a,0x1010,local_a4,unaff_SS);
  WRITEPRIVATEPROFILESTRING
            (0x1058,auStack_125 + 1,unaff_SS,local_24,unaff_SS,local_a4,unaff_SS,0xb8);
  FUN_1010_03fe(DAT_10f8_00b6,local_24,10);
  FUN_1058_1d3a(0x217f,0x1010,local_a4,unaff_SS);
  uVar2 = 0x10f8;
  WRITEPRIVATEPROFILESTRING
            (0x1058,auStack_125 + 1,unaff_SS,local_24,unaff_SS,local_a4,unaff_SS,0xb8);
  FUN_1010_03fe(DAT_10f8_009e,local_24,10,uVar2);
  FUN_1058_1d3a(0x21a4,0x1010,local_a4,unaff_SS);
  uVar2 = 0x10f8;
  WRITEPRIVATEPROFILESTRING
            (0x1058,auStack_125 + 1,unaff_SS,local_24,unaff_SS,local_a4,unaff_SS,0xb8);
  FUN_1010_03fe(DAT_10f8_4d6c & 0xff,local_24,10,uVar2);
  FUN_1058_1d3a(0x21c8,0x1010,local_a4,unaff_SS);
  uVar2 = 0x10f8;
  WRITEPRIVATEPROFILESTRING
            (0x1058,auStack_125 + 1,unaff_SS,local_24,unaff_SS,local_a4,unaff_SS,0xb8);
  FUN_1010_03fe(DAT_10f8_4d6c >> 8,local_24,10,uVar2);
  FUN_1058_1d3a(0x21bb,0x1010,local_a4,unaff_SS);
  uVar2 = 0x10f8;
  WRITEPRIVATEPROFILESTRING
            (0x1058,auStack_125 + 1,unaff_SS,local_24,unaff_SS,local_a4,unaff_SS,0xb8);
  FUN_1010_03fe((undefined1)DAT_10f8_4d6e,local_24,10,uVar2);
  FUN_1058_1d3a(0x2197,0x1010,local_a4,unaff_SS);
  uVar2 = 0x10f8;
  WRITEPRIVATEPROFILESTRING
            (0x1058,auStack_125 + 1,unaff_SS,local_24,unaff_SS,local_a4,unaff_SS,0xb8);
  FUN_1010_03fe(DAT_10f8_4d6e._1_1_,local_24,10,uVar2);
  FUN_1058_1d3a(0x218d,0x1010,local_a4,unaff_SS);
  WRITEPRIVATEPROFILESTRING
            (0x1058,auStack_125 + 1,unaff_SS,local_24,unaff_SS,local_a4,unaff_SS,0xb8);
  return;
}



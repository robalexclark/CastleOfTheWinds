// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1008:1d4c; signature and types are provisional.
// Calls: [FUN_1040_1cd0, FUN_1040_1d38, FUN_1048_0000, FUN_1010_01e0, FUN_1010_03fe, KERNEL::WRITEPRIVATEPROFILESTRING, FUN_1010_00bc]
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
  uStack_4 = 0x10d8;
  iVar1 = FUN_1040_1cd0(0x80,auStack_125 + 1);
  auStack_125[iVar1] = 0x5c;
  FUN_1048_0000(auStack_125 + iVar1 + 1,0x2e2);
  uVar2 = FUN_1010_01e0(auStack_125 + iVar1 + 1,0x196);
  FUN_1010_00bc(uVar2);
  FUN_1040_1d38(0x2174,0x1010,local_a4,unaff_SS);
  WRITEPRIVATEPROFILESTRING
            (0x1040,auStack_125 + 1,unaff_SS,(undefined1 *)&DAT_10d8_41a0,0x10d8,local_a4,unaff_SS,
             0xb8);
  FUN_1040_1d38(0x2211,0x32f0,local_a4,unaff_SS);
  uVar3 = 0x10d8;
  WRITEPRIVATEPROFILESTRING
            (0x1040,auStack_125 + 1,unaff_SS,(undefined1 *)&DAT_10d8_4294,0x10d8,local_a4,unaff_SS,
             0xb8);
  FUN_1040_1d38(0x2208,0x32f0,local_a4,unaff_SS);
  uVar2 = 0x10d8;
  WRITEPRIVATEPROFILESTRING
            (0x1040,auStack_125 + 1,unaff_SS,(undefined1 *)&DAT_10d8_49c8,0x10d8,local_a4,unaff_SS,
             0xb8);
  FUN_1010_03fe(DAT_10d8_4d74,local_24,10,uVar2,uVar3);
  FUN_1040_1d38(0x2163,0x1010,local_a4,unaff_SS);
  uVar2 = 0x10d8;
  WRITEPRIVATEPROFILESTRING
            (0x1040,auStack_125 + 1,unaff_SS,local_24,unaff_SS,local_a4,unaff_SS,0xb8);
  FUN_1010_03fe(DAT_10d8_00b2,local_24,10,uVar2);
  FUN_1040_1d38(0x21da,0x1010,local_a4,unaff_SS);
  uVar2 = 0x10d8;
  WRITEPRIVATEPROFILESTRING
            (0x1040,auStack_125 + 1,unaff_SS,local_24,unaff_SS,local_a4,unaff_SS,0xb8);
  FUN_1010_03fe(DAT_10d8_00b4,local_24,10,uVar2);
  FUN_1040_1d38(0x21f4,0x1010,local_a4,unaff_SS);
  uVar2 = 0x10d8;
  WRITEPRIVATEPROFILESTRING
            (0x1040,auStack_125 + 1,unaff_SS,local_24,unaff_SS,local_a4,unaff_SS,0xb8);
  FUN_1010_03fe(DAT_10d8_4d60,local_24,10,uVar2);
  FUN_1040_1d38(0x2226,0x1010,local_a4,unaff_SS);
  uVar3 = 0x10d8;
  WRITEPRIVATEPROFILESTRING
            (0x1040,auStack_125 + 1,unaff_SS,local_24,unaff_SS,local_a4,unaff_SS,0xb8);
  FUN_1010_03fe(DAT_10d8_04d6,local_24,10);
  FUN_1040_1d38(0x2232,0x1010,local_a4,unaff_SS);
  uVar2 = 0x10d8;
  WRITEPRIVATEPROFILESTRING
            (0x1040,auStack_125 + 1,unaff_SS,local_24,unaff_SS,local_a4,unaff_SS,0xb8);
  FUN_1010_03fe(DAT_10d8_4e29,local_24,10,uVar2,uVar3);
  FUN_1040_1d38(0x21d1,0x1010,local_a4,unaff_SS);
  uVar2 = 0x10d8;
  WRITEPRIVATEPROFILESTRING
            (0x1040,auStack_125 + 1,unaff_SS,local_24,unaff_SS,local_a4,unaff_SS,0xb8);
  FUN_1010_03fe(DAT_10d8_0786,local_24,10,uVar2);
  FUN_1040_1d38(0x221a,0x1010,local_a4,unaff_SS);
  WRITEPRIVATEPROFILESTRING
            (0x1040,auStack_125 + 1,unaff_SS,local_24,unaff_SS,local_a4,unaff_SS,0xb8);
  FUN_1010_03fe(DAT_10d8_00b6,local_24,10);
  FUN_1040_1d38(0x217f,0x1010,local_a4,unaff_SS);
  uVar2 = 0x10d8;
  WRITEPRIVATEPROFILESTRING
            (0x1040,auStack_125 + 1,unaff_SS,local_24,unaff_SS,local_a4,unaff_SS,0xb8);
  FUN_1010_03fe(DAT_10d8_009e,local_24,10,uVar2);
  FUN_1040_1d38(0x21a4,0x1010,local_a4,unaff_SS);
  uVar2 = 0x10d8;
  WRITEPRIVATEPROFILESTRING
            (0x1040,auStack_125 + 1,unaff_SS,local_24,unaff_SS,local_a4,unaff_SS,0xb8);
  FUN_1010_03fe(DAT_10d8_4e72 & 0xff,local_24,10,uVar2);
  FUN_1040_1d38(0x21c8,0x1010,local_a4,unaff_SS);
  uVar2 = 0x10d8;
  WRITEPRIVATEPROFILESTRING
            (0x1040,auStack_125 + 1,unaff_SS,local_24,unaff_SS,local_a4,unaff_SS,0xb8);
  FUN_1010_03fe(DAT_10d8_4e72 >> 8,local_24,10,uVar2);
  FUN_1040_1d38(0x21bb,0x1010,local_a4,unaff_SS);
  uVar2 = 0x10d8;
  WRITEPRIVATEPROFILESTRING
            (0x1040,auStack_125 + 1,unaff_SS,local_24,unaff_SS,local_a4,unaff_SS,0xb8);
  FUN_1010_03fe((undefined1)DAT_10d8_4e74,local_24,10,uVar2);
  FUN_1040_1d38(0x2197,0x1010,local_a4,unaff_SS);
  uVar2 = 0x10d8;
  WRITEPRIVATEPROFILESTRING
            (0x1040,auStack_125 + 1,unaff_SS,local_24,unaff_SS,local_a4,unaff_SS,0xb8);
  FUN_1010_03fe(DAT_10d8_4e74._1_1_,local_24,10,uVar2);
  FUN_1040_1d38(0x218d,0x1010,local_a4,unaff_SS);
  WRITEPRIVATEPROFILESTRING
            (0x1040,auStack_125 + 1,unaff_SS,local_24,unaff_SS,local_a4,unaff_SS,0xb8);
  return;
}



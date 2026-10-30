// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1008:2242; signature and types are provisional.
// Calls: [FUN_1058_1cd2, FUN_1060_0000, KERNEL::GETPRIVATEPROFILESTRING, KERNEL::GETPRIVATEPROFILEINT, FUN_1058_1d3a]
// Callers: [FUN_1000_0000]

void __cdecl16far FUN_1008_2242(void)

{
  bool bVar1;
  int iVar2;
  uint uVar3;
  uint uVar4;
  int unaff_BP;
  undefined2 unaff_SS;
  undefined1 local_10c [127];
  undefined1 auStack_8d [130];
  undefined1 local_b;
  undefined2 local_a;
  uint local_8;
  undefined2 local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  local_b = 0;
  iVar2 = FUN_1058_1cd2(0x80,auStack_8d + 1);
  auStack_8d[iVar2] = 0x5c;
  FUN_1060_0000(auStack_8d + iVar2 + 1,0x2e2);
  FUN_1058_1d3a(0x2174,0x1060,local_10c,unaff_SS);
  GETPRIVATEPROFILESTRING
            (0x1058,auStack_8d + 1,unaff_SS,0x50,(undefined1 *)&DAT_10f8_40ae,0x10f8,&local_b,
             unaff_SS,local_10c,unaff_SS,0xb8);
  FUN_1058_1d3a(0x2211,0x2cf0,local_10c,unaff_SS);
  GETPRIVATEPROFILESTRING
            (0x1058,auStack_8d + 1,unaff_SS,0x50,(undefined1 *)&DAT_10f8_418e,0x10f8,&local_b,
             unaff_SS,local_10c,unaff_SS,0xb8);
  FUN_1058_1d3a(0x2208,0x2cf0,local_10c,unaff_SS);
  GETPRIVATEPROFILESTRING
            (0x1058,auStack_8d + 1,unaff_SS,0x50,(undefined1 *)&DAT_10f8_48c2,0x10f8,&local_b,
             unaff_SS,local_10c,unaff_SS,0xb8);
  FUN_1058_1d3a(0x2163,0x2cf0,local_10c,unaff_SS);
  DAT_10f8_4c6e =
       GETPRIVATEPROFILEINT(0x1058,auStack_8d + 1,unaff_SS,DAT_10f8_4c6e,local_10c,unaff_SS,0xb8);
  FUN_1058_1d3a(0x21da,0x2cf0,local_10c,unaff_SS);
  DAT_10f8_00b2 = GETPRIVATEPROFILEINT(0x1058,auStack_8d + 1,unaff_SS,1,local_10c,unaff_SS,0xb8);
  FUN_1058_1d3a(0x21f4,0x2cf0,local_10c,unaff_SS);
  DAT_10f8_00b4 = GETPRIVATEPROFILEINT(0x1058,auStack_8d + 1,unaff_SS,1,local_10c,unaff_SS,0xb8);
  FUN_1058_1d3a(0x2226,0x2cf0,local_10c,unaff_SS);
  DAT_10f8_4c5a = GETPRIVATEPROFILEINT(0x1058,auStack_8d + 1,unaff_SS,0,local_10c,unaff_SS,0xb8);
  FUN_1058_1d3a(0x2232,0x2cf0,local_10c,unaff_SS);
  DAT_10f8_05b2 = GETPRIVATEPROFILEINT(0x1058,auStack_8d + 1,unaff_SS,0,local_10c,unaff_SS,0xb8);
  FUN_1058_1d3a(0x21d1,0x2cf0,local_10c,unaff_SS);
  DAT_10f8_4d23 = GETPRIVATEPROFILEINT(0x1058,auStack_8d + 1,unaff_SS,0,local_10c,unaff_SS,0xb8);
  FUN_1058_1d3a(0x221a,0x2cf0,local_10c,unaff_SS);
  DAT_10f8_01ca = GETPRIVATEPROFILEINT(0x1058,auStack_8d + 1,unaff_SS,1,local_10c,unaff_SS,0xb8);
  FUN_1058_1d3a(0x217f,0x2cf0,local_10c,unaff_SS);
  DAT_10f8_00b6 = GETPRIVATEPROFILEINT(0x1058,auStack_8d + 1,unaff_SS,1,local_10c,unaff_SS,0xb8);
  FUN_1058_1d3a(0x21a4,0x2cf0,local_10c,unaff_SS);
  DAT_10f8_009e = GETPRIVATEPROFILEINT(0x1058,auStack_8d + 1,unaff_SS,1,local_10c,unaff_SS,0xb8);
  FUN_1058_1d3a(0x21c8,0x2cf0,local_10c,unaff_SS);
  local_a = 0;
  bVar1 = false;
  uVar3 = GETPRIVATEPROFILEINT(0x1058,auStack_8d + 1,unaff_SS,0,local_10c,unaff_SS,0xb8);
  local_6 = 0;
  if ((uVar3 < 0x14) || (0x48 < uVar3)) {
    bVar1 = true;
  }
  else {
    DAT_10f8_4d6e = 0;
    DAT_10f8_4d6c = uVar3;
  }
  local_8 = uVar3;
  if (!bVar1) {
    FUN_1058_1d3a(0x21bb,0x2cf0,local_10c,unaff_SS);
    local_8 = GETPRIVATEPROFILEINT(0x1058,auStack_8d + 1,unaff_SS,0,local_10c,unaff_SS,0xb8);
    if ((local_8 < 0x14) || (0x48 < local_8)) {
      bVar1 = true;
    }
    else {
      DAT_10f8_4d6c = DAT_10f8_4d6c | local_8 << 8;
      DAT_10f8_4d6e = DAT_10f8_4d6e | local_8 >> 8;
    }
    uVar3 = uVar3 + local_8;
  }
  local_6 = 0;
  if (!bVar1) {
    FUN_1058_1d3a(0x2197,0x2cf0,local_10c,unaff_SS);
    local_8 = GETPRIVATEPROFILEINT(0x1058,auStack_8d + 1,unaff_SS,0,local_10c,unaff_SS,0xb8);
    if ((local_8 < 0x14) || (0x48 < local_8)) {
      bVar1 = true;
    }
    else {
      DAT_10f8_4d6e = DAT_10f8_4d6e | local_8;
    }
    uVar3 = uVar3 + local_8;
  }
  local_6 = 0;
  if (!bVar1) {
    FUN_1058_1d3a(0x218d,0x2cf0,local_10c,unaff_SS);
    uVar4 = GETPRIVATEPROFILEINT(0x1058,auStack_8d + 1,unaff_SS,0,local_10c,unaff_SS,0xb8);
    if ((uVar4 < 0x14) || (0x48 < uVar4)) {
      bVar1 = true;
    }
    else {
      DAT_10f8_4d6e = DAT_10f8_4d6e | uVar4 << 8;
    }
    uVar3 = uVar3 + uVar4;
  }
  if ((bVar1) || (uVar3 != 0xe6)) {
    DAT_10f8_4d6e = 0;
    DAT_10f8_4d6c = 0;
  }
  return;
}



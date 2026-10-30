// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1008:027a; signature and types are provisional.
// Calls: [USER::UPDATEWINDOW, USER::SHOWWINDOW, USER::CREATEWINDOW]
// Callers: [FUN_1000_0000]

bool __cdecl16far FUN_1008_027a(void)

{
  uint uVar1;
  undefined2 unaff_SI;
  int iVar2;
  undefined2 unaff_CS;
  bool bVar3;
  
  DAT_10f8_412c = DAT_10f8_4128;
  DAT_10f8_412e = -2 - (DAT_10f8_4134 * 5 - DAT_10f8_412a);
  if (DAT_10f8_009e == 0) {
    iVar2 = 0;
  }
  else {
    uVar1 = (uint)(DAT_10f8_4134 * 3) >> 1;
    uVar1 = uVar1 - 0x1a & ~-(uint)(uVar1 < 0x1a);
    DAT_10f8_412e = DAT_10f8_412e - (uVar1 + 0x1f);
    iVar2 = uVar1 + 0x1f;
  }
  iVar2 = CREATEWINDOW(unaff_CS,0,0,DAT_10f8_3d28,1,DAT_10f8_4cc0,DAT_10f8_412e,DAT_10f8_4128,iVar2,
                       0,0,(undefined2 *)&DAT_10f8_46b0,0xd4,0x10f8,0xd4,0x10f8,unaff_SI);
  bVar3 = iVar2 != 0;
  DAT_10f8_4eae = iVar2;
  if (bVar3) {
    SHOWWINDOW(0x2cf0,1);
    UPDATEWINDOW(0x2cf0,DAT_10f8_4eae,iVar2);
  }
  return bVar3;
}



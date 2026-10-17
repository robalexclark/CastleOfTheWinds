// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a0:11f8; signature and types are provisional.
// Calls: [USER::SETRECT, USER::INVALIDATERECT]
// Callers: [FUN_1040_0000]

void __stdcall16far FUN_10a0_11f8(void)

{
  uint uVar1;
  uint uVar2;
  int unaff_BP;
  undefined2 unaff_CS;
  undefined2 unaff_SS;
  undefined1 local_c [8];
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  uVar1 = DAT_10f8_4d20 + (uint)DAT_10f8_4d1d;
  uVar2 = (uint)DAT_10f8_4d1c + DAT_10f8_4d20;
  SETRECT(unaff_CS,((((uVar2 - DAT_10f8_0480 & -(uint)(uVar2 < DAT_10f8_0480)) + DAT_10f8_0480) -
                    DAT_10f8_4be8) + 1) * 0x20,
          ((((uVar1 - DAT_10f8_0482 & -(uint)(uVar1 < DAT_10f8_0482)) + DAT_10f8_0482) -
           DAT_10f8_3d84) + 1) * 0x20,(((uint)DAT_10f8_4d1c - DAT_10f8_4d20) - DAT_10f8_4be8) * 0x20
          ,(((uint)DAT_10f8_4d1d - DAT_10f8_4d20) - DAT_10f8_3d84) * 0x20,local_c);
  INVALIDATERECT(0x2cf0,0,local_c,unaff_SS,DAT_10f8_4eae);
  return;
}



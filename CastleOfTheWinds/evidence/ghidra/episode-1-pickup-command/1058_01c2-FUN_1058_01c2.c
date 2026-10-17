// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1058:01c2; signature and types are provisional.
// Calls: [USER::CLIENTTOSCREEN, USER::SETCURSORPOS]
// Callers: [FUN_1040_082c, FUN_1040_0000, FUN_1040_0bf2, FUN_1058_0252, FUN_1040_0eb2, FUN_1040_0972]

void __stdcall16far FUN_1058_01c2(uint param_1,uint param_2)

{
  uint uVar1;
  int unaff_BP;
  undefined2 unaff_CS;
  undefined2 unaff_SS;
  undefined2 uVar2;
  int local_8;
  int local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  param_1 = (DAT_10f8_3d84 - param_1 & ~-(uint)(DAT_10f8_3d84 < param_1)) + param_1;
  local_8 = ((((DAT_10f8_495e + DAT_10f8_3d84) - param_1 &
              -(uint)(DAT_10f8_495e + DAT_10f8_3d84 < param_1)) + param_1) - DAT_10f8_3d84) * 0x20 +
            0x10;
  uVar1 = DAT_10f8_4be8 + DAT_10f8_4d68;
  param_2 = (DAT_10f8_4be8 - param_2 & ~-(uint)(DAT_10f8_4be8 < param_2)) + param_2;
  local_6 = (((param_2 - uVar1 & -(uint)(param_2 < uVar1)) + uVar1) - DAT_10f8_4be8) * 0x20 + 0x10;
  uVar2 = DAT_10f8_4eae;
  CLIENTTOSCREEN(unaff_CS,&local_8,unaff_SS);
  SETCURSORPOS(0x2cf0,local_6,local_8,uVar2);
  return;
}



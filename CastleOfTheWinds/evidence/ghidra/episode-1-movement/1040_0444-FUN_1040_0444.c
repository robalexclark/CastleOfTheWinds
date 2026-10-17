// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1040:0444; signature and types are provisional.
// Calls: [FUN_1040_056c, USER::SETSCROLLPOS]
// Callers: [FUN_10b0_0ba6, FUN_1040_0780, FUN_1040_0000]

void __stdcall16far FUN_1040_0444(int param_1,int param_2,int param_3)

{
  byte bVar1;
  byte bVar2;
  uint uVar3;
  uint uVar4;
  undefined2 unaff_CS;
  undefined2 uVar5;
  
  DAT_10f8_4d1e = DAT_10f8_4d1c;
  DAT_10f8_4d1f = DAT_10f8_4d1d;
  bVar1 = (byte)param_3;
  bVar2 = (byte)param_2;
  if (((DAT_10f8_00b4 != 0) && ((*(byte *)((param_3 * 0x40 + param_2) * 3 + 0xce3) & 0x20) != 0)) &&
     ((param_1 != 0 ||
      ((*(byte *)(((uint)DAT_10f8_4d1c * 0x40 + (uint)DAT_10f8_4d1d) * 3 + 0xce3) & 0x20) == 0)))) {
    DAT_10f8_4d1c = bVar1;
    DAT_10f8_4d1d = bVar2;
    FUN_1040_056c(param_2,param_3);
    bVar1 = DAT_10f8_4d1c;
    bVar2 = DAT_10f8_4d1d;
  }
  DAT_10f8_4d1d = bVar2;
  DAT_10f8_4d1c = bVar1;
  uVar3 = (uint)DAT_10f8_4d1d;
  if ((uVar3 < (uint)(DAT_10f8_0336 + DAT_10f8_3d84)) ||
     (uVar5 = unaff_CS, (uint)(DAT_10f8_4dde - DAT_10f8_0336) < uVar3)) {
    uVar3 = uVar3 - DAT_10f8_033a;
    if ((int)uVar3 < 0) {
      uVar3 = 0;
    }
    uVar4 = DAT_10f8_0482 - DAT_10f8_495e;
    DAT_10f8_3d84 = (uVar3 - uVar4 & -(uint)(uVar3 < uVar4)) + uVar4;
    DAT_10f8_4dde = DAT_10f8_3d84 + DAT_10f8_495e;
    uVar5 = 0x2cf0;
    SETSCROLLPOS(unaff_CS,1,DAT_10f8_3d84,0);
  }
  uVar3 = (uint)DAT_10f8_4d1c;
  if ((uVar3 < (uint)(DAT_10f8_0334 + DAT_10f8_4be8)) ||
     ((uint)(DAT_10f8_3cf6 - DAT_10f8_0334) < uVar3)) {
    uVar3 = uVar3 - DAT_10f8_0338;
    if ((int)uVar3 < 0) {
      uVar3 = 0;
    }
    uVar4 = DAT_10f8_0480 - DAT_10f8_4d68;
    DAT_10f8_4be8 = (uVar3 - uVar4 & -(uint)(uVar3 < uVar4)) + uVar4;
    DAT_10f8_3cf6 = DAT_10f8_4be8 + DAT_10f8_4d68;
    SETSCROLLPOS(uVar5,1,DAT_10f8_4be8,1);
  }
  return;
}



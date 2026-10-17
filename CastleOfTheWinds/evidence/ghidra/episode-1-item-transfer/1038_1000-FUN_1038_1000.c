// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1038:1000; signature and types are provisional.
// Calls: [FUN_1090_2c98, FUN_10a0_14ce, FUN_1058_1178]
// Callers: [FUN_1020_0ed0, FUN_1038_0f62]

undefined2 __cdecl16far FUN_1038_1000(void)

{
  int *piVar1;
  int iVar2;
  int *piVar3;
  int iVar4;
  uint uVar5;
  uint uVar6;
  
  piVar1 = (int *)*DAT_10f8_4eba;
  piVar3 = piVar1 + 2;
  iVar2 = *piVar1;
  do {
    if (piVar1 + iVar2 + 2 <= piVar3) {
      return 0;
    }
    uVar5 = (uint)*(byte *)(*(int *)*piVar3 + 0x16);
    uVar6 = (uint)*(byte *)(*(int *)*piVar3 + 0x17);
    iVar4 = FUN_10a0_14ce(uVar6,uVar5,DAT_10f8_4d1d,DAT_10f8_4d1c);
    if (iVar4 != 0) {
      if ((*(byte *)((uVar5 * 0x40 + uVar6) * 3 + 0xce3) & 4) == 0) {
        uVar5 = FUN_1058_1178(uVar6,uVar5,DAT_10f8_4d1d,DAT_10f8_4d1c);
        uVar6 = FUN_1090_2c98(*(undefined2 *)*piVar3);
        if ((uVar6 & 0xff) < uVar5) goto LAB_1038_10af;
      }
      if (((*(byte *)(*(int *)*piVar3 + 10) & 0xb) == 1 | 2U) != 0) {
        return 1;
      }
    }
LAB_1038_10af:
    piVar3 = piVar3 + 1;
  } while( true );
}



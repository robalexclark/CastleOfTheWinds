// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1050:1574; signature and types are provisional.
// Calls: [FUN_10a0_21ce, FUN_1050_1546, FUN_10a0_21a8]
// Callers: [FUN_1050_1136]

undefined2 __stdcall16far FUN_1050_1574(uint param_1,undefined2 param_2,undefined2 param_3)

{
  int iVar1;
  int unaff_BP;
  uint uVar2;
  uint uVar3;
  int local_8;
  int local_6 [3];
  
  local_6[2] = unaff_BP + 1;
  local_6[1] = 0x10f8;
  uVar2 = 0;
  do {
    if (param_1 != uVar2) {
      FUN_1050_1546(uVar2,param_2,param_3,&local_8,local_6);
      uVar3 = *(uint *)((local_6[0] * 0x40 + local_8) * 3 + 0xce2) & 0xff;
      iVar1 = FUN_10a0_21a8(uVar3);
      if ((iVar1 == 2) && (iVar1 = FUN_10a0_21ce(uVar3), iVar1 == 0)) {
        return 1;
      }
    }
    uVar2 = uVar2 + 2;
    if (6 < uVar2) {
      return 0;
    }
  } while( true );
}



// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1058:062a; signature and types are provisional.
// Calls: [KERNEL::LOCALLOCK, FUN_1040_07e0, FUN_1058_11ae, KERNEL::LOCALUNLOCK]
// Callers: [FUN_1098_1190, FUN_10a8_34fa]

undefined2 __stdcall16far
FUN_1058_062a(uint param_1,uint *param_2,uint *param_3,undefined2 param_4,undefined2 param_5)

{
  int iVar1;
  uint uVar2;
  undefined2 *puVar3;
  int unaff_BP;
  uint local_c;
  uint local_a;
  int local_8;
  int *local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  local_8 = 1;
  do {
    FUN_1058_11ae(local_8,param_4,param_5,&local_c,&local_a);
    iVar1 = FUN_1040_07e0((local_a * 0x40 + local_c) * 3 + 0xce2);
    if (iVar1 != 0) {
      if ((param_1 != 0) &&
         (uVar2 = (uint)*(byte *)((local_a * 0x40 + local_c) * 3 + 0xce4), uVar2 != 0)) {
        puVar3 = (undefined2 *)&DAT_10f8_4960 + uVar2;
        local_6 = (int *)LOCALLOCK(0x1040,*puVar3);
        if ((((param_1 & 1) != 0) && (*local_6 != 0)) || (((param_1 & 2) != 0 && (local_6[1] != 0)))
           ) {
          LOCALUNLOCK(0x2cf0,*puVar3);
          goto LAB_1058_06f2;
        }
        LOCALUNLOCK(0x2cf0,*puVar3);
      }
      if ((((param_1 & 4) == 0) || (DAT_10f8_4d1c != local_a)) || (DAT_10f8_4d1d != local_c)) {
        *param_3 = local_a;
        *param_2 = local_c;
        return 1;
      }
    }
LAB_1058_06f2:
    local_8 = local_8 + 1;
    if (8 < local_8) {
      return 0;
    }
  } while( true );
}



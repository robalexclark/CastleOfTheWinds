// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1040:0630; signature and types are provisional.
// Calls: [FUN_1028_0804, FUN_1040_11ac, KERNEL::LOCALUNLOCK, KERNEL::LOCALLOCK]
// Callers: [FUN_1090_34b8, FUN_1080_1bf0]

undefined2 __stdcall16far
FUN_1040_0630(uint param_1,uint *param_2,uint *param_3,undefined2 param_4,undefined2 param_5)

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
  uStack_4 = 0x10d8;
  local_8 = 1;
  do {
    FUN_1040_11ac(local_8,param_4,param_5,&local_c,&local_a);
    iVar1 = FUN_1028_0804((local_a * 0x40 + local_c) * 3 + 0xcf2);
    if (iVar1 != 0) {
      if ((param_1 != 0) &&
         (uVar2 = (uint)*(byte *)((local_a * 0x40 + local_c) * 3 + 0xcf4), uVar2 != 0)) {
        puVar3 = (undefined2 *)&DAT_10d8_4a66 + uVar2;
        local_6 = (int *)LOCALLOCK(0x1028,*puVar3);
        if ((((param_1 & 1) != 0) && (*local_6 != 0)) || (((param_1 & 2) != 0 && (local_6[1] != 0)))
           ) {
          LOCALUNLOCK(0x32f0,*puVar3);
          goto LAB_1040_06f8;
        }
        LOCALUNLOCK(0x32f0,*puVar3);
      }
      if ((((param_1 & 4) == 0) || (DAT_10d8_4e22 != local_a)) || (DAT_10d8_4e23 != local_c)) {
        *param_3 = local_a;
        *param_2 = local_c;
        return 1;
      }
    }
LAB_1040_06f8:
    local_8 = local_8 + 1;
    if (8 < local_8) {
      return 0;
    }
  } while( true );
}



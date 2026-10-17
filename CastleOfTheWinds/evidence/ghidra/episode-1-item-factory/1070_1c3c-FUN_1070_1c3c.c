// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1070:1c3c; signature and types are provisional.
// Calls: [FUN_1070_2a26, KERNEL::LOCALUNLOCK, FUN_1058_0314, FUN_1070_258e, KERNEL::LOCALLOCK, FUN_1068_0b7c]
// Callers: [FUN_1068_07c2]

undefined2 __stdcall16far FUN_1070_1c3c(uint param_1,int param_2,uint param_3,undefined2 param_4)

{
  undefined2 uVar1;
  undefined1 *puVar2;
  uint uVar3;
  int iVar4;
  undefined2 uVar5;
  undefined2 uVar6;
  int local_8;
  
  local_8 = 0;
  uVar6 = param_4;
  puVar2 = (undefined1 *)LOCALLOCK();
  if ((param_3 == 0) && ((param_1 & 0x40) == 0)) {
    param_3 = FUN_1070_2a26(param_1,0xe,0x215,0x2cf0,param_2);
    param_3 = param_3 & 0xff;
  }
  *puVar2 = 8;
  puVar2[1] = (undefined1)param_3;
  *(uint *)(puVar2 + 8) = *(uint *)(puVar2 + 8) & 0xffbf | 0x80;
  iVar4 = param_3 * 6;
  uVar5 = 0x1070;
  uVar1 = *(undefined2 *)(iVar4 + 0x1d52);
  *(undefined2 *)(puVar2 + 2) = *(undefined2 *)(iVar4 + 0x1d50);
  *(undefined2 *)(puVar2 + 4) = uVar1;
  if (param_3 == 0) {
    puVar2[9] = puVar2[9] | 1;
  }
  else if ((param_1 & 1) == 0) {
    if ((param_1 & 0xc) == 0) {
      uVar5 = 0x1058;
      uVar3 = FUN_1058_0314(100);
      if ((uint)((param_2 + 10) * 2) <= uVar3) goto LAB_1070_1cfb;
    }
    local_8 = FUN_1070_258e(param_1,0xf,param_2,param_4);
    local_8 = local_8 * 5;
  }
LAB_1070_1cfb:
  LOCALUNLOCK(uVar5,param_4,uVar6);
  iVar4 = FUN_1068_0b7c(0,0,0,*(undefined2 *)(iVar4 + 0x1d4e),0x38,3,param_4);
  if ((iVar4 == 0) ||
     ((local_8 != 0 && (iVar4 = FUN_1068_0b7c(0,0,0,local_8,3,3,param_4), iVar4 == 0)))) {
    param_4 = 0;
  }
  return param_4;
}



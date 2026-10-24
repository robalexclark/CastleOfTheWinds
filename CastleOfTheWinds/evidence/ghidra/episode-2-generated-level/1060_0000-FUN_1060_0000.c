// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1060:0000; signature and types are provisional.
// Calls: []
// Callers: [FUN_1050_0162, FUN_1050_17b0, FUN_10d0_0eda, FUN_1050_06d2, NUMBERDLGPROC]

char * __stdcall16far FUN_1060_0000(undefined2 *param_1,undefined2 *param_2,int *param_3)

{
  char *pcVar1;
  char *pcVar2;
  undefined2 uVar3;
  undefined2 uVar4;
  int iVar5;
  
                    /* Segment:    13
                       Offset:     000276d0
                       Length:     0e70
                       Min Alloc:  0e70
                       Flags:      1d10
                           Code
                           Discardable
                           Moveable
                           LoadOnCall
                           Impure (Non-shareable)
                        */
  pcVar1 = (char *)*param_3;
  if ((pcVar1[9] & 0x80U) != 0) {
    if ((*(byte *)(*param_3 + 9) & 0x10) == 0) {
      uVar3 = *(undefined2 *)(pcVar1 + 0xc);
      uVar4 = *(undefined2 *)(pcVar1 + 0xe);
    }
    else {
      uVar3 = *(undefined2 *)(pcVar1 + 0x1c);
      uVar4 = *(undefined2 *)(pcVar1 + 0x1e);
    }
    *param_2 = uVar3;
    param_2[1] = uVar4;
    if ((pcVar1[9] & 0x20U) != 0) {
      pcVar2 = *(char **)(pcVar1 + 0x20);
      uVar3 = *(undefined2 *)(pcVar1 + 0x22);
      *param_1 = pcVar2;
      param_1[1] = uVar3;
      return pcVar2;
    }
    pcVar2 = *(char **)(pcVar1 + 0x10);
    uVar3 = *(undefined2 *)(pcVar1 + 0x12);
    param_2 = param_1;
    goto LAB_1060_020b;
  }
  switch(*pcVar1) {
  case '\x02':
    *param_2 = 0x96;
    param_2[1] = 0;
    *param_1 = 200;
    break;
  case '\x03':
  case '\x05':
    *param_2 = 200;
    param_2[1] = 0;
    *param_1 = 0x15e;
    break;
  case '\x04':
    *param_2 = 0x2ee;
    param_2[1] = 0;
    *param_1 = 5000;
    break;
  case '\x06':
    iVar5 = (uint)(byte)pcVar1[1] * 0xd + 0x454;
    goto LAB_1060_00f9;
  case '\a':
    iVar5 = (uint)(byte)pcVar1[1] * 0xc + 0x6f6;
LAB_1060_00f9:
    uVar3 = *(undefined2 *)(iVar5 + 6);
    *param_2 = *(undefined2 *)(iVar5 + 4);
    param_2[1] = uVar3;
    uVar3 = *(undefined2 *)(iVar5 + 8);
    uVar4 = *(undefined2 *)(iVar5 + 10);
LAB_1060_0111:
    *param_1 = uVar3;
    param_1[1] = uVar4;
    return (char *)0x1060;
  case '\b':
    iVar5 = (uint)(byte)pcVar1[1] * 0xe + 0x5e8;
    goto LAB_1060_014d;
  case '\t':
    iVar5 = (uint)(byte)pcVar1[1] * 0xe + 0x56a;
LAB_1060_014d:
    uVar3 = *(undefined2 *)(iVar5 + 8);
    *param_2 = *(undefined2 *)(iVar5 + 6);
    param_2[1] = uVar3;
    uVar3 = *(undefined2 *)(iVar5 + 10);
    uVar4 = *(undefined2 *)(iVar5 + 0xc);
    goto LAB_1060_0111;
  case '\n':
  case '\v':
    *param_2 = 500;
    param_2[1] = 0;
    *param_1 = 2000;
    break;
  case '\f':
    *param_2 = 500;
    param_2[1] = 0;
    *param_1 = 6000;
    break;
  case '\r':
    *param_2 = 0x1e;
    param_2[1] = 0;
    *param_1 = 0x32;
    break;
  case '\x0e':
    *param_2 = 0x5dc;
    param_2[1] = 0;
    *param_1 = 4000;
    break;
  default:
    pcVar2 = (char *)s_Description_10d8_00c8;
    goto LAB_1060_0200;
  case '\x11':
    pcVar2 = (char *)s_Undistributed_points_available__e_10d8_01ea + 10;
    goto LAB_1060_0200;
  case '\x12':
    pcVar2 = *(char **)(pcVar1 + 0x12);
    uVar3 = *(undefined2 *)(pcVar1 + 0x14);
    *param_1 = pcVar2;
    param_1[1] = uVar3;
    goto LAB_1060_020b;
  case '\x13':
    pcVar2 = (char *)0x1388;
    goto LAB_1060_0200;
  case '\x14':
    pcVar2 = (char *)s_XXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXX_10d8_0010 + 0x54;
LAB_1060_0200:
    uVar3 = 0;
    *param_2 = pcVar2;
    param_2[1] = 0;
    param_2 = param_1;
LAB_1060_020b:
    *param_2 = pcVar2;
    param_2[1] = uVar3;
    return pcVar2;
  }
  param_1[1] = 0;
  return pcVar1;
}


